using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapOpenApi("/openapi/{documentName}.yaml");
}

app.MapGet("/saudacao", () =>
{
    var currentDate = DateTime.Now;
    string mensagem = (currentDate.DayOfWeek == DayOfWeek.Saturday ||
        currentDate.DayOfWeek == DayOfWeek.Sunday) ? "Bom final de semana!" : "Seguimos na luta!";
    var saudacao = new Saudacao(currentDate, mensagem);
    app.Logger.LogInformation($"Gerado objeto: {JsonSerializer.Serialize(saudacao)}");
    return saudacao;
})
.WithName("GetSaudacao");

app.MapGet("/data-hora", () =>
{
    var currentDate = DateTime.Now;
    return new DataHora(currentDate.ToString("yyyy-MM-dd"), currentDate.ToString("HH:mm:ss"));
})
.WithName("GetDataHora");

app.MapGet("/conta-matematica", (double valor1, double valor2) =>
{
    return new ContaMatematica(valor1, valor2, valor1 + valor2);
})
.WithName("GetContaMatematica");

app.Run();

internal record Saudacao(DateTime DataAtual, string Mensagem);
internal record DataHora(string DiaHoje, string HoraAtual);
internal record ContaMatematica(double Valor1, double Valor2, double Resultado);
