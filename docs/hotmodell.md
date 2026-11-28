# Hotmodell – deadline-appen

Vecka 3. Fyra team (Sälj, Ekonomi, Support, Utveckling) delar nu samma app och samma databas.
Kundens krav: **inget team får se eller ändra ett annat teams uppgifter.**

## 1. Vad vi skyddar, och varför det är värdefullt

Appen sparar uppgifter: titel, deadline, prioritet, status och vilket team uppgiften tillhör (`TeamId`).
Det finns inga roller eller admin. Varje team äger sina egna uppgifter.

Det känsliga är **titlarna**. Redan titeln avslöjar saker. Ekonomis uppgifter är till exempel:

- "Lönekörning december – granska innan utbetalning"
- "Bonusunderlag ledningsgrupp (konfidentiellt)"
- "Byt lösenord till bankportalen"

**Om ekonomis uppgifter läcker** får andra team veta saker de inte ska veta, till exempel att
ledningsgruppen får bonus. Uppgiften om bankportalen visar också vad en angripare kan rikta in sig på.

**Om någon ändrar eller raderar ekonomis uppgifter** kan viktiga saker missas. Markeras
"Lönekörning december" som klar, eller flyttas dess deadline, kan granskningen hoppas över och lönen bli fel.

**Om teamen inte kan lita på appen** slutar de använda den, och då försvinner det som deadline-funktionen
har gett: att leveranser inte missas.

## 2. Systemet och förtroendegränserna

```mermaid
flowchart LR
    subgraph Opalitlig["Litar inte på (användarens dator)"]
        R[React-app<br/>team-väljare]
        C[curl / Postman]
    end
    subgraph Palitlig["Litar på (vår server)"]
        A[".NET API<br/>läser X-Team-headern"]
        D[(SQLite<br/>uppgifter + TeamId)]
    end
    subgraph GitHub
        P[Pull request]
        G[GitHub Actions<br/>bygg, test, format]
    end
    R -.->|"X-Team, id, titel, teamId, söktext"| A
    C -.->|"vad som helst"| A
    A --> D
    P -.-> G
```

De streckade pilarna korsar en förtroendegräns. Allt som kommer över gränsen mellan webbläsaren och API:t
kan användaren ändra: varje fält, varje header och varje id i adressen. Det spelar ingen roll vad React-appen
skickar, bara vad någon med curl kan skicka.

Viktigt för den här veckan: det finns ingen inloggning. API:t avgör vilket team du tillhör enbart
utifrån headern `X-Team`. Saknas headern räknas du som `utveckling`.

## 3. Hot per gräns, sorterade efter STRIDE

### Gräns: webbläsare → API

| STRIDE | Hot |
|---|---|
| S – Spoofing | Vem som helst kan skicka `X-Team: ekonomi` och bli ekonomi. API:t tror på headern rakt av. |
| T – Tampering | Ändra eller radera ett annat teams uppgift genom att byta id i `PUT`, `PUT …/done` eller `DELETE /api/todos/{id}`. |
| T – Tampering | Skicka `teamId` i anropet för att flytta en uppgift till ett annat team, eller skapa en uppgift i ett annat team. |
| T – Tampering | Skicka `isDeleted: true` för att gömma en uppgift så att den försvinner ur listan. |
| R – Repudiation | Inget loggas om vem som skapat, ändrat eller raderat en uppgift. `DELETE` tar bort raden helt, så spåren försvinner. Eftersom `X-Team` kan förfalskas bevisar den inte heller vem det var. |
| I – Information disclosure | Läsa ett annat teams uppgift genom att byta id i `GET /api/todos/{id}`. |
| I – Information disclosure | Skriva SQL i sökfältet (`/api/todos/search`) och få se alla teams uppgifter. |
| I – Information disclosure | `UseDeveloperExceptionPage` är påslaget, så ett fel visar hela stacktracen med kod- och databasdetaljer. |
| I – Information disclosure | `403` i stället för `404` skulle avslöja att en uppgift finns. |
| D – Denial of service | Ingen begränsning av antal anrop. Någon kan fylla databasen med uppgifter eller göra tunga sökningar om och om igen. Titeln är begränsad till 200 tecken, vilket hjälper lite. |
| E – Elevation of privilege | Den som inte skickar `X-Team` blir automatiskt `utveckling` och får se utvecklingsteamets uppgifter. |
| E – Elevation of privilege | Genom `teamId` i anropet kan ett team göra saker i ett annat teams namn. |

### Gräns: andra webbplatser → API

| STRIDE | Hot |
|---|---|
| I / T | CORS är satt till `AllowAnyOrigin`, så vilken webbplats som helst kan anropa API:t från en besökares webbläsare. |

### Gräns: pull request → GitHub Actions

| STRIDE | Hot |
|---|---|
| T – Tampering | Den som kan öppna en pull request kan ändra workflow-filen och köra egen kod i GitHub Actions. Mindre troligt i ett skolprojekt, men värt att känna till. |

## 4. Topp fem: mest troliga och mest skadliga

| # | Hot | STRIDE | Troligt? | Gör ont? | Status |
|---|---|---|---|---|---|
| 1 | Läsa eller ändra ett annat teams uppgift genom att byta id | I, T | Ja | Mycket | Lagat (MB-1) |
| 2 | Flytta eller skapa uppgifter i ett annat team med `teamId` i anropet | T, E | Ja | Mycket | Öppet |
| 3 | SQL i sökfältet visar alla teams uppgifter | I | Ja | Mycket | Lagat (MB-2) |
| 4 | Förfalska `X-Team: ekonomi` | S | Ja | Mycket | Accepterat till vecka 4 |
| 5 | Stacktrace i felmeddelanden | I | Ja | Lite, men hjälper nästa attack | Öppet |

**Varför just de här fem**

1. **Byta id** är nummer ett på OWASP Top 10 (trasig åtkomstkontroll). Det räcker att ändra en siffra i adressen,
   och det bryter direkt mot kundens krav. Lagat i MB-1: `FindAsync` filtrerar nu på team, och ett annat teams
   uppgift ger `404`.
2. **`teamId` i anropet** är lika enkelt att utnyttja och bryter också mot kravet. Någon kan flytta ekonomis
   uppgifter till sig själv och sedan läsa dem, eller lägga in falska uppgifter hos ekonomi.
3. **SQL-injektion** ger tillgång till allt i databasen på en gång, inte bara en uppgift i taget. Lagat i MB-2:
   sökningen använder LINQ, så söktexten skickas som en parameter och kan aldrig bli SQL.
4. **Förfalskad `X-Team`** är det enklaste hotet av alla. Hela uppdelningen mellan team vilar på den här headern.
   Läraren har sagt att vi litar på headern den här veckan och att riktig inloggning kommer vecka 4, men hotet finns
   och ska stå med.
5. **Stacktrace** gör ingen skada i sig, men den visar hur koden och databasen ser ut. Det gör nästa attack, till
   exempel SQL-injektion, mycket lättare.

Repudiation och denial of service kom inte med i topp fem. De är verkliga, men mindre troliga eller mindre skadliga
än hoten ovan just nu. Saknad loggning blir viktigare när riktig inloggning finns.
