using System.Text.Json;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddHttpClient();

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

app.MapPost("/filme", async (BuscaFilmeRequest request, IHttpClientFactory httpClientFactory) =>
{
    if (string.IsNullOrWhiteSpace(request.TextoDescritivo))
    {
        return Results.BadRequest(new { mensagem = "Informe um texto descritivo." });
    }

    var textoDescritivo = request.TextoDescritivo.Trim();
    var textoPesquisa = Uri.EscapeDataString(textoDescritivo);
    var primeiraLetra = char.ToLowerInvariant(textoDescritivo[0]);
    var urlImdb = $"https://v3.sg.media-imdb.com/suggestion/{primeiraLetra}/{textoPesquisa}.json";

    using var client = httpClientFactory.CreateClient();
    using var response = await client.GetAsync(urlImdb);

    if (!response.IsSuccessStatusCode)
    {
        return Results.Problem("Não foi possível consultar o IMDb no momento.", statusCode: StatusCodes.Status502BadGateway);
    }

    await using var stream = await response.Content.ReadAsStreamAsync();
    using var document = await JsonDocument.ParseAsync(stream);

    if (!document.RootElement.TryGetProperty("d", out var resultados) || resultados.ValueKind != JsonValueKind.Array)
    {
        return Results.NotFound(new { mensagem = "Nenhum filme encontrado para a descrição informada." });
    }

    foreach (var item in resultados.EnumerateArray())
    {
        if (item.TryGetProperty("q", out var tipo) && tipo.GetString() == "feature")
        {
            var nomeFilme = item.TryGetProperty("l", out var titulo) ? titulo.GetString() : null;
            var imdbId = item.TryGetProperty("id", out var id) ? id.GetString() : null;

            return Results.Ok(new BuscaFilmeResponse(nomeFilme ?? string.Empty, imdbId ?? string.Empty));
        }
    }

    return Results.NotFound(new { mensagem = "Nenhum filme encontrado para a descrição informada." });
})
.WithName("BuscarFilmePorDescricao");

app.Run();

internal record Saudacao(DateTime DataAtual, string Mensagem);
internal record DataHora(string DiaHoje, string HoraAtual);
internal record BuscaFilmeRequest(string TextoDescritivo);
internal record BuscaFilmeResponse(string NomeFilme, string ImdbId);
