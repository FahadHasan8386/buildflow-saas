using Blazored.LocalStorage;
using BuildFlow.Client;
using BuildFlow.Client.Auth;
using BuildFlow.Client.Services;
using Microsoft.AspNetCore.Components.Authorization;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

var apiBaseUrl = builder.Configuration["ApiBaseUrl"] ?? "https://localhost:7240";

builder.Services.AddBlazoredLocalStorage();
builder.Services.AddAuthorizationCore();

builder.Services.AddScoped<CustomAuthStateProvider>();
builder.Services.AddScoped<AuthenticationStateProvider>(sp => sp.GetRequiredService<CustomAuthStateProvider>());
builder.Services.AddScoped<AuthHeaderHandler>();

builder.Services.AddHttpClient("PublicApi", client => client.BaseAddress = new Uri(apiBaseUrl));
builder.Services.AddHttpClient("AuthorizedApi", client => client.BaseAddress = new Uri(apiBaseUrl))
    .AddHttpMessageHandler<AuthHeaderHandler>();

builder.Services.AddScoped<WorkspaceState>();
builder.Services.AddScoped<IAuthClientService, AuthClientService>();
builder.Services.AddScoped<IUserClientService, UserClientService>();
builder.Services.AddScoped<ITenantClientService, TenantClientService>();
builder.Services.AddScoped<IMemberClientService, MemberClientService>();
builder.Services.AddScoped<IRoleClientService, RoleClientService>();
builder.Services.AddScoped<IInvitationClientService, InvitationClientService>();
builder.Services.AddScoped<IProjectClientService, ProjectClientService>();
builder.Services.AddScoped<INotificationClientService, NotificationClientService>();

await builder.Build().RunAsync();