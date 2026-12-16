# pdf-viewer-sdk-blazor-demos

This repository contains Syncfusion Blazor Spreadsheet sample applications. Each sample is available as a Blazor Server app and a Blazor WebAssembly (WASM) app, targeting .NET 8, .NET 10, or .NET 11.

## Applications

| Hosting model | How it runs |
| --- | --- |
| Server | Razor components execute on the server; the browser connects to the server over SignalR. |
| WebAssembly | Razor components execute in the browser. An ASP.NET Core host serves the client app and its static assets. Run the host project, not the client project directly. |

Each framework version has its own solution and project. From the repository root, choose one row below:

| App | Solution | Project to run | Local URL |
| --- | --- | --- | --- |
| Server .NET 8 | `Blazor-Server-Demos/Blazor_Server_Demos_NET8.sln` | `Blazor-Server-Demos/Blazor_Server_Demos_NET8.csproj` | `http://localhost:61600` |
| Server .NET 10 | `Blazor-Server-Demos/Blazor_Server_Demos_NET10.sln` | `Blazor-Server-Demos/Blazor_Server_Demos_NET10.csproj` | `http://localhost:61600` |
| Server .NET 11 | `Blazor-Server-Demos/Blazor_Server_Demos_NET11.sln` | `Blazor-Server-Demos/Blazor_Server_Demos_NET11.csproj` | `http://localhost:61600` |
| WASM .NET 8 | `Blazor-WASM-Demos/Blazor_WASM_Demos_NET8.sln` | `Blazor-WASM-Demos/Blazor_WASM_Demos/Blazor_WASM_Demos_NET8.csproj` | `http://localhost:5280` |
| WASM .NET 10 | `Blazor-WASM-Demos/Blazor_WASM_Demos_NET10.sln` | `Blazor-WASM-Demos/Blazor_WASM_Demos/Blazor_WASM_Demos_NET10.csproj` | `http://localhost:5280` |
| WASM .NET 11 | `Blazor-WASM-Demos/Blazor_WASM_Demos_NET11.sln` | `Blazor-WASM-Demos/Blazor_WASM_Demos/Blazor_WASM_Demos_NET11.csproj` | `http://localhost:5280` |

The local URLs come from the launch settings shared by each hosting model. If the port is already in use, stop the other app or configure a different URL.

## Prerequisites

- Install the .NET SDK for the version you want to run: .NET 8, .NET 10, or .NET 11. Check installed SDKs with `dotnet --list-sdks`.
- Ensure NuGet package sources are reachable so project dependencies can be restored.
- Run the commands below from the repository root.

## Run an application

1. Pick one app from the table above.
2. Restore its solution, replacing `<solution-path>` with that row's solution:

   ```sh
   dotnet restore <solution-path>
   ```

3. Run its project, replacing `<project-path>` with that row's project:

   ```sh
   dotnet run --project <project-path>
   ```

4. Open the corresponding local URL from the table.

`dotnet run` also builds the selected project and its project references. To build without starting the app, use:

```sh
dotnet build <solution-path>
```

### Example: Server .NET 8

```sh
dotnet restore Blazor-Server-Demos/Blazor_Server_Demos_NET8.sln
dotnet run --project Blazor-Server-Demos/Blazor_Server_Demos_NET8.csproj
```

Open `http://localhost:61600`.

### Example: WASM .NET 8

```sh
dotnet restore Blazor-WASM-Demos/Blazor_WASM_Demos_NET8.sln
dotnet run --project Blazor-WASM-Demos/Blazor_WASM_Demos/Blazor_WASM_Demos_NET8.csproj
```

Open `http://localhost:5280`. The host project builds and serves the associated `.Client` project.

## Visual Studio

Open the solution for the desired hosting model and framework from the table. Set the corresponding `Blazor_Server_Demos_NET*` project or WASM host project as the startup project, then run it. For WASM, use the host project rather than its `.Client` project.
