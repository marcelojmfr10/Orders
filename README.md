# Proyecto Web C#
## Backend: Web API .Net Core 8
## Frontend: Blazor WebAssembly .Net Core 8
## Librería de clases compartida .Net Core 8

## Configuración de secretos

`appsettings.json` no guarda credenciales. En desarrollo se leen con user-secrets:

```
cd Orders/Orders.Backend
dotnet user-secrets set "ConnectionStrings:AzureStorage" "<cadena de conexión>"
dotnet user-secrets set "Mail:Password" "<app password>"
dotnet user-secrets set "jwtKey" "<clave aleatoria de 32 caracteres o más>"
```

Fuera de desarrollo, usar variables de entorno: `ConnectionStrings__AzureStorage`, `Mail__Password`, `jwtKey`.
