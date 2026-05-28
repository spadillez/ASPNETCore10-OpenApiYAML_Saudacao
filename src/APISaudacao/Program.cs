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

app.MapGet("/filme", async (string descricao, IHttpClientFactory httpClientFactory, IConfiguration configuration, CancellationToken cancellationToken) =>
{
    if (string.IsNullOrWhiteSpace(descricao))
    {
        return Results.BadRequest(new { erro = "Informe o parâmetro 'descricao' com um texto descritivo do filme." });
    }

    var apiKey = configuration["Omdb:ApiKey"] ?? Environment.GetEnvironmentVariable("OMDB_API_KEY");
    if (string.IsNullOrWhiteSpace(apiKey))
    {
        return Results.Problem("Chave da API OMDb não configurada. Configure 'Omdb:ApiKey' ou a variável de ambiente 'OMDB_API_KEY'.", statusCode: StatusCodes.Status500InternalServerError);
    }

    var client = httpClientFactory.CreateClient();
    var requestUrl = $"https://www.omdbapi.com/?apikey={Uri.EscapeDataString(apiKey)}&type=movie&s={Uri.EscapeDataString(descricao)}";

    OmdbSearchResponse? omdbResponse;
    try
    {
        var response = await client.GetAsync(requestUrl, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return Results.Problem("Falha ao consultar serviço de filmes.", statusCode: StatusCodes.Status502BadGateway);
        }

        omdbResponse = await response.Content.ReadFromJsonAsync<OmdbSearchResponse>(cancellationToken);
    }
    catch (HttpRequestException)
    {
        return Results.Problem("Falha de comunicação ao consultar serviço de filmes.", statusCode: StatusCodes.Status502BadGateway);
    }
    catch (TaskCanceledException) when (!cancellationToken.IsCancellationRequested)
    {
        return Results.Problem("Tempo esgotado ao consultar serviço de filmes.", statusCode: StatusCodes.Status504GatewayTimeout);
    }
    catch (JsonException)
    {
        return Results.Problem("Resposta inválida ao consultar serviço de filmes.", statusCode: StatusCodes.Status502BadGateway);
    }

    if (omdbResponse?.Response?.Equals("True", StringComparison.OrdinalIgnoreCase) != true ||
        omdbResponse.Search is null ||
        omdbResponse.Search.Length == 0)
    {
        return Results.NotFound(new { mensagem = "Nenhum filme encontrado para a descrição informada." });
    }

    var filme = omdbResponse.Search[0];
    return Results.Ok(new FilmeSugerido(filme.Title, filme.Year, filme.ImdbID));
})
.WithName("GetFilmePorDescricao");

app.Run();

internal record Saudacao(DateTime DataAtual, string Mensagem);
internal record DataHora(string DiaHoje, string HoraAtual);
internal record FilmeSugerido(string Nome, string Ano, string ImdbId);

internal sealed class OmdbSearchResponse
{
    public OmdbSearchItem[]? Search { get; set; }
    public string? Response { get; set; }
}

internal sealed class OmdbSearchItem
{
    public string Title { get; set; } = string.Empty;
    public string Year { get; set; } = string.Empty;
    public string ImdbID { get; set; } = string.Empty;
}
