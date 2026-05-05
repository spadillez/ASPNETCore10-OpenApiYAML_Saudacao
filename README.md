# ASPNETCore10-OpenApiYAML_Saudacao
Exemplo de API REST com saudações baseado em .NET 10 + ASP.NET Core e que faz expõe a especificação OpenAPI também no formato YAML.

## Endpoint: demonstração

### Requisição
- **Método:** `GET`
- **Rota:** `/demonstracao`
- **Parâmetros de query:**
  - `x` (decimal)
  - `y` (decimal)

Exemplo:

`GET /demonstracao?x=10&y=3`

### Resposta

Retorna os valores recebidos e a diferença (`x - y`).

Exemplo de resposta:

```json
{
  "x": 10,
  "y": 3,
  "diferenca": 7
}
```
