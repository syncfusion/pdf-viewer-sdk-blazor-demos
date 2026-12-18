using Microsoft.Extensions.AI;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace BlazorDemos.Service
{
    public sealed class CloudflareAiOptions
    {
        /// <summary>Full OpenAI-compatible endpoint, ending with /chat/completions.</summary>
        public string BaseUrl { get; init; } = string.Empty;
        /// <summary>Cloudflare AI Gateway token, sent as cf-aig-authorization.</summary>
        public string ApiToken { get; init; } = string.Empty;
        public string Model { get; init; } = string.Empty;
        /// <summary>Optional BYOK alias, sent as cf-aig-byok-alias.</summary>
        public string? ByokAlias { get; init; }
    }

    /// <summary>
    /// IChatClient that sends requests to the Cloudflare AI Gateway OpenAI endpoint (/openai/chat/completions).
    /// The tokens stay on the server and are never sent to the browser.
    /// </summary>
    public sealed class CloudflareChatClient : IChatClient
    {
        private readonly HttpClient _httpClient;
        private readonly CloudflareAiOptions _options;

        public CloudflareChatClient(HttpClient httpClient, CloudflareAiOptions options)
        {
            _httpClient = httpClient;
            _options = options;
        }

        public async Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            var body = new
            {
                model = string.IsNullOrWhiteSpace(options?.ModelId) ? _options.Model : options.ModelId,
                messages = messages.Select(m => new { role = ConvertRole(m.Role), content = GetText(m) }).ToArray()
            };

            using var request = new HttpRequestMessage(HttpMethod.Post, _options.BaseUrl);
            request.Headers.TryAddWithoutValidation("cf-aig-authorization", $"Bearer {_options.ApiToken}");
            if (!string.IsNullOrWhiteSpace(_options.ByokAlias))
            {
                request.Headers.TryAddWithoutValidation("cf-aig-byok-alias", _options.ByokAlias);
            }
            request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

            using HttpResponseMessage response = await _httpClient.SendAsync(request, cancellationToken);
            string json = await response.Content.ReadAsStringAsync(cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                // Log the status and the error code/message only, never the prompt or tokens.
                string message = $"Cloudflare AI request failed with status {(int)response.StatusCode}. {DescribeErrors(json)}";
                Console.WriteLine(message);
                throw new HttpRequestException(message);
            }

            using JsonDocument doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;

            string? text = ExtractContent(root);
            if (string.IsNullOrWhiteSpace(text))
            {
                string fields = root.ValueKind == JsonValueKind.Object
                    ? string.Join(", ", root.EnumerateObject().Select(p => p.Name))
                    : root.ValueKind.ToString();
                Console.WriteLine($"Cloudflare AI returned an unexpected format. Top-level fields: {fields}");
                throw new InvalidOperationException("Cloudflare AI returned a response in an unexpected format.");
            }

            var chatResponse = new ChatResponse(new ChatMessage(ChatRole.Assistant, text));
            if (root.TryGetProperty("model", out JsonElement model) && model.ValueKind == JsonValueKind.String)
            {
                chatResponse.ModelId = model.GetString();
            }
            // AzureAIService reads Usage.TotalTokenCount, so always provide it.
            chatResponse.Usage = ExtractUsage(root);
            return chatResponse;
        }

        public async IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            [EnumeratorCancellation] CancellationToken cancellationToken = default)
        {
            // One non-streaming request, returned as a single update.
            ChatResponse response = await GetResponseAsync(messages, options, cancellationToken);
            yield return new ChatResponseUpdate(ChatRole.Assistant, response.Text);
        }

        public object? GetService(Type serviceType, object? serviceKey = null) =>
            serviceKey is null && serviceType.IsInstanceOfType(this) ? this : null;

        public void Dispose() { }

        private static string ConvertRole(ChatRole role)
        {
            if (role == ChatRole.System) return "system";
            if (role == ChatRole.Assistant) return "assistant";
            if (role == ChatRole.Tool) return "tool";
            return "user";
        }

        private static string GetText(ChatMessage message) =>
            !string.IsNullOrWhiteSpace(message.Text)
                ? message.Text
                : string.Concat(message.Contents.OfType<TextContent>().Select(c => c.Text));

        private static string? ExtractContent(JsonElement root)
        {
            if (!root.TryGetProperty("choices", out JsonElement choices) ||
                choices.ValueKind != JsonValueKind.Array || choices.GetArrayLength() == 0 ||
                !choices[0].TryGetProperty("message", out JsonElement message) ||
                !message.TryGetProperty("content", out JsonElement content))
            {
                return null;
            }

            if (content.ValueKind == JsonValueKind.String)
            {
                return content.GetString();
            }
            if (content.ValueKind == JsonValueKind.Array)
            {
                var parts = new List<string>();
                foreach (JsonElement item in content.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        parts.Add(item.GetString() ?? string.Empty);
                    }
                    else if (item.ValueKind == JsonValueKind.Object &&
                             item.TryGetProperty("text", out JsonElement t) && t.ValueKind == JsonValueKind.String)
                    {
                        parts.Add(t.GetString() ?? string.Empty);
                    }
                }
                return string.Concat(parts);
            }
            return null;
        }

        private static UsageDetails ExtractUsage(JsonElement root)
        {
            var details = new UsageDetails { InputTokenCount = 0, OutputTokenCount = 0, TotalTokenCount = 0 };
            if (!root.TryGetProperty("usage", out JsonElement usage) || usage.ValueKind != JsonValueKind.Object)
            {
                return details;
            }

            long input = GetInt64(usage, "prompt_tokens") ?? GetInt64(usage, "input_tokens") ?? 0;
            long output = GetInt64(usage, "completion_tokens") ?? GetInt64(usage, "output_tokens") ?? 0;
            details.InputTokenCount = input;
            details.OutputTokenCount = output;
            details.TotalTokenCount = GetInt64(usage, "total_tokens") ?? input + output;
            return details;
        }

        private static long? GetInt64(JsonElement element, string name) =>
            element.TryGetProperty(name, out JsonElement v) && v.TryGetInt64(out long result) ? result : null;

        private static string DescribeErrors(string json)
        {
            try
            {
                using JsonDocument doc = JsonDocument.Parse(json);
                JsonElement root = doc.RootElement;

                if (root.TryGetProperty("error", out JsonElement error))
                {
                    if (error.ValueKind == JsonValueKind.String)
                    {
                        return error.GetString() ?? string.Empty;
                    }
                    if (error.ValueKind == JsonValueKind.Object)
                    {
                        return string.Join(" | ", new[] { "type", "code", "message" }
                            .Select(n => error.TryGetProperty(n, out JsonElement v) ? v.ToString() : null)
                            .Where(s => !string.IsNullOrWhiteSpace(s)));
                    }
                }

                if (root.TryGetProperty("errors", out JsonElement errors) && errors.ValueKind == JsonValueKind.Array)
                {
                    return string.Join(" | ", errors.EnumerateArray().Select(e =>
                        $"code {(e.TryGetProperty("code", out JsonElement c) ? c.ToString() : "?")}: {(e.TryGetProperty("message", out JsonElement m) ? m.ToString() : "")}"));
                }
            }
            catch (JsonException) { }
            return string.Empty;
        }
    }
}
