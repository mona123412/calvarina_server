using Calvarina.Server.Api.Hosting;

var builder = WebApplication.CreateBuilder(new WebApplicationOptions
{
    Args = args,
    ContentRootPath = ContentRootLocator.Find(args)
});

var options = builder.Configuration.GetSection("Calvarina").Get<CalvarinaServerOptions>() ?? new CalvarinaServerOptions();
if (!Path.IsPathRooted(options.DatabasePath))
    options.DatabasePath = Path.Combine(builder.Environment.ContentRootPath, options.DatabasePath);

builder.Services.AddCalvarinaServerApi(options);

var app = builder.Build();
await app.InitializeCalvarinaAsync();

app.UseWebSockets();
app.UseDefaultFiles();
app.UseStaticFiles(new StaticFileOptions
{
    // Le pagine cambiano con gli aggiornamenti del server: niente cache vecchie sui browser.
    OnPrepareResponse = ctx => ctx.Context.Response.Headers.CacheControl = "no-cache"
});
app.MapCalvarinaServerApi();

app.Run();
