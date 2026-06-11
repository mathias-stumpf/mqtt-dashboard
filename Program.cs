// ...existing code...
using espnodered.Services;
using Microsoft.Extensions.FileProviders;
using System.IO;

var builder = WebApplication.CreateBuilder(args);

// Registre serviços (adicione ou mantenha o que já existir)
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddSingleton<MqttService>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("PermitirQualquerOrigem", p =>
        p.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

var app = builder.Build();

// Configura o pipeline de requisições HTTP.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

// Serve os arquivos estáticos em /front (Services/front)
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(Path.Combine(builder.Environment.ContentRootPath, "Services", "front")),
    RequestPath = "/front"
});

app.UseHttpsRedirection();

// --- ATIVAÇÃO DO CORS ---
app.UseCors("PermitirQualquerOrigem");

app.UseAuthorization();

app.MapControllers();

// Inicializa a conexão MQTT de forma assíncrona assim que a API inicia
var mqttService = app.Services.GetRequiredService<MqttService>();
await mqttService.IniciarAsync();

app.Run();
// ...existing code...