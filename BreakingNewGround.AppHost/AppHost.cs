using Aspire.Hosting;

var builder = DistributedApplication.CreateBuilder(args);

builder.AddDotnetProject("web", "../BreakingNewGround.Server/BreakingNewGround.Server.csproj");

#pragma warning disable DF0001 // Marks undisposed anonymous objects from method invocations.
builder.Build().Run();
#pragma warning restore DF0001 // Marks undisposed anonymous objects from method invocations.