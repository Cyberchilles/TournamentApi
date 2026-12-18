# Tournament API

Autor projektu — Cyberchilles.

API GraphQL do obsługi turniejów pucharowych. ASP.NET Core, HotChocolate, SQLite, Entity Framework Core i JWT.

## Uruchomienie

Wymagany .NET 10 SDK.

```bash
dotnet run --urls http://localhost:5080
```

Endpoint GraphQL: `http://localhost:5080/graphql`.
Baza SQLite jest tworzona automatycznie przy pierwszym uruchomieniu.

## Operacje

Queries: `tournaments`, `tournament`, `users`, `matches`, `getMatchesForRound`, `myMatches`.

Mutations: `register`, `login`, `createTournament`, `addParticipant`, `generateBracket`, `getMatchesForRound`, `start`, `play`, `finish`.

`myMatches` wymaga nagłówka `Authorization: Bearer <token>`.

Drabinka jest generowana przed rozpoczęciem turnieju. Przy niepełnej liczbie uczestników stosowane są wolne losy. Zwycięzcy awansują automatycznie do kolejnej rundy.
