using Template.Api.Configuration;
using Template.Api.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<AppConfiguration>(builder.Configuration);

builder.Services
    .AddCors(options =>
    {
        options.AddPolicy("AllowFrontends", policy =>
        {
            policy.WithOrigins(builder.Configuration["AllowedOrigins"]?.Split(';') ?? ["https://localhost:5001"])
                    .AllowAnyMethod()
                    .AllowAnyHeader()
                    .AllowCredentials();
        });
    })
    .AddEndpointsApiExplorer()
    .ConfigureSwagger()
    .ConfigureAuthentication(builder.Configuration)
    .ConfigureServices(builder.Configuration);

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Template API v1");

        options.EnablePersistAuthorization();
    });
}

app.UseHttpsRedirection();
app.UseCors("AllowFrontends");
app.UseAuthentication();
app.UseAuthorization();
app.MapEndpoints();

app.Run();