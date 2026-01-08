# SearchBar MCP inside React.NET

Sample exécutable démontrant une barre de recherche React qui utilise un backend .NET avec Ollama (LLM local) et un serveur MCP SQL Server .NET pour interroger AdventureWorks2022. L'interface affiche soit un tableau, soit un graphique selon l'intention détectée.

**Architecture full .NET** : Le serveur MCP est implémenté en .NET 8 Minimal API, exposant les tools `getSchema` et `query` via des endpoints REST. L'API backend n'accède jamais directement à SQL Server, tout passe par le serveur MCP (pattern "MCP inside").

## Architecture

```mermaid
flowchart TD
    User[Utilisateur] -->|Question| Frontend[Frontend React]
    Frontend -->|POST /ask| API[API .NET]
    API -->|Router LLM| Router[Intent Router]
    Router -->|intent: table/chart| Agent[Table Agent / Chart Agent]
    Agent -->|Boucle tool-calling| LLM[Ollama LLM]
    LLM -->|Tool: getSchema/query| Agent
    Agent -->|HTTP GET /tools/getSchema| MCP[Serveur MCP .NET]
    Agent -->|HTTP POST /tools/query| MCP
    MCP -->|Validation SQL + Guardrails| SQL[SQL Server<br/>AdventureWorks2022]
    SQL -->|Données| MCP
    MCP -->|Résultat JSON| Agent
    Agent -->|UiPlan + Data| API
    API -->|JSON| Frontend
    Frontend -->|Rendu| Table[Table HTML] 
    Frontend -->|Rendu| Chart[LineChart Recharts]
```

## Prérequis

- Docker et Docker Compose
- Fichier `AdventureWorks2022.bak` (téléchargeable depuis [Microsoft](https://learn.microsoft.com/en-us/sql/samples/adventureworks-install-configure))

## Installation

1. **Cloner le repository** (ou utiliser ce dossier)

2. **Placer le fichier de backup**
   ```bash
   # Créer le dossier backup s'il n'existe pas
   mkdir -p sql/backup
   
   # Placer AdventureWorks2022.bak dans sql/backup/
   # Exemple: sql/backup/AdventureWorks2022.bak
   ```

3. **Démarrer les services**
   ```bash
   docker-compose up -d
   ```

4. **Initialiser SQL Server** (après que SQL Server soit prêt, ~30 secondes)
   ```bash
   # Exécuter les scripts d'initialisation depuis le conteneur
   docker exec -i searchbar-sqlserver /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -i /scripts/01-create-login.sql
   docker exec -i searchbar-sqlserver /opt/mssql-tools/bin/sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -i /scripts/02-restore-aw.sql
   ```
   
   Ou depuis l'hôte si vous avez sqlcmd installé :
   ```bash
   sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -i sql/init/01-create-login.sql
   sqlcmd -S localhost -U sa -P "YourStrong@Passw0rd" -i sql/init/02-restore-aw.sql
   ```

5. **Télécharger le modèle Ollama**
   ```bash
   # Attendre que le conteneur Ollama soit prêt (quelques secondes)
   docker exec searchbar-ollama ollama pull qwen2.5:7b-instruct
   ```

6. **Vérifier que tout fonctionne**
   ```bash
   # Vérifier les healthchecks
   curl http://localhost:8080/health
   curl http://localhost:4000/health
   ```

7. **Accéder à l'application**
   - Ouvrir http://localhost:5173 dans votre navigateur

## Structure du projet

```
/
├── docker-compose.yml          # Orchestration des 5 services
├── README.md                   # Ce fichier
├── sql/
│   ├── backup/                 # Placez AdventureWorks2022.bak ici
│   └── init/
│       ├── 01-create-login.sql # Création du login read-only
│       └── 02-restore-aw.sql   # Restauration idempotente
├── mcp-sqlserver-dotnet/      # Serveur MCP .NET 8 Minimal API
│   ├── Program.cs             # Endpoints /tools/getSchema, /tools/query, /health
│   ├── Services/QueryValidator.cs # Guardrails SQL
│   ├── Models/                # SchemaResponse, QueryRequest, QueryResponse
│   ├── Mcp.SqlServer.csproj
│   └── Dockerfile
├── mcp-sqlserver/             # [LEGACY] Ancien serveur Node.js (non utilisé)
├── api/                        # API .NET 8 Minimal API
│   ├── Program.cs              # Configuration et endpoint /ask
│   ├── Llm/OllamaClient.cs     # Client Ollama
│   ├── Mcp/McpClient.cs        # Client MCP
│   ├── Agents/
│   │   ├── IntentRouter.cs     # Détection table/chart
│   │   ├── TableAgent.cs       # Agent pour tableaux
│   │   └── ChartAgent.cs       # Agent pour graphiques
│   ├── Models/UiPlan.cs        # Modèle de réponse
│   ├── Api.csproj
│   └── Dockerfile
└── web/                        # Frontend React + Vite + TypeScript
    ├── src/
    │   ├── App.tsx             # Composant principal
    │   ├── components/
    │   │   ├── SearchBar.tsx   # Barre de recherche
    │   │   ├── ResultView.tsx  # Rendu conditionnel
    │   │   ├── DataTable.tsx   # Table HTML
    │   │   └── DataChart.tsx   # LineChart Recharts
    │   └── types.ts            # Types TypeScript
    ├── package.json
    ├── vite.config.ts
    └── Dockerfile
```

## Flow détaillé

1. **Frontend** : L'utilisateur tape une question dans la barre de recherche
2. **API .NET** : Reçoit la question via `POST /ask`
3. **Intent Router** : Le LLM analyse la question et retourne `"table"` ou `"chart"`
4. **Agent** (Table ou Chart) : Boucle de tool-calling :
   - Le LLM peut demander `{"tool": "getSchema"}` → L'API appelle `GET /tools/getSchema` sur le serveur MCP .NET
   - Le LLM peut exécuter `{"tool": "query", "sql": "...", "parameters": {...}}` → L'API appelle `POST /tools/query` sur le serveur MCP .NET
   - Le serveur MCP .NET valide la requête SQL avec guardrails stricts (SELECT uniquement, paramétrage obligatoire, TOP 200 max, timeout 10s)
   - Le serveur MCP .NET exécute la requête sur SQL Server (compte `mcp_ro` read-only)
   - Le LLM reçoit les résultats et produit `{"final": {"kind": "...", "title": "...", "view": {...}}}`
5. **Assembly** : L'API combine le `final` avec les `data` (rows) pour créer le `UiPlan`
6. **Frontend** : Affiche soit une table HTML, soit un LineChart selon `kind`

## Sécurité SQL

Le serveur MCP .NET implémente des guardrails stricts via `QueryValidator` :
- ✅ Seules les requêtes `SELECT` sont autorisées (validation `trim + startsWith`)
- ❌ Interdiction de `;`, commentaires (`--`, `/*`, `*/`)
- ❌ Interdiction de tokens DDL/DML : `INSERT`, `UPDATE`, `DELETE`, `MERGE`, `DROP`, `ALTER`, `CREATE`, `EXEC`, `EXECUTE`, `SP_`, `XP_`, `TRUNCATE`, `BACKUP`, `RESTORE`
- ✅ **Paramétrage obligatoire** : la requête doit contenir au moins un paramètre `@paramName`
- ✅ Ajout automatique de `TOP 200` si absent (ou remplacement si > 200)
- ✅ Timeout de 10 secondes (connection + command)
- ✅ Compte SQL `mcp_ro` read-only avec permissions minimales (`db_datareader`)
- ✅ Logging avec `traceId` (header `x-trace-id`)

## Exemples de requêtes

### Chart
1. **"donne moi un graphique du chiffre d'affaires par mois en 2014"**
   - Affiche un LineChart avec les mois en abscisse et le CA en ordonnée

2. **"graphique évolution du CA par mois (année 2014)"**
   - Affiche un graphique linéaire de l'évolution du chiffre d'affaires mensuel

### Table
3. **"liste moi les 10 produits les plus vendus en 2014"**
   - Affiche un tableau avec les produits et leurs quantités

4. **"top 20 produits vendus en 2014"**
   - Affiche un tableau des 20 meilleurs produits par quantité vendue

## Configuration

### Variables d'environnement

- **OLLAMA_MODEL** : Modèle Ollama à utiliser (défaut: `qwen2.5:7b-instruct`, configurable via env)
- **OLLAMA_URL** : URL d'Ollama (défaut: `http://ollama:11434`)
- **MCP_URL** : URL du serveur MCP .NET (défaut: `http://mcp-sqlserver-dotnet:4000`)
- **VITE_API_URL** : URL de l'API pour le frontend (défaut: `http://localhost:8080`)
- **SQL_SERVER**, **SQL_PORT**, **SQL_DATABASE**, **SQL_USER**, **SQL_PASSWORD** : Configuration SQL pour le serveur MCP .NET

### Ports

- **Web** : 5173
- **API** : 8080
- **SQL Server** : 1433
- **MCP Server** : 4000
- **Ollama** : 11434

## Architecture "MCP inside" (full .NET)

Ce sample implémente le pattern **"MCP inside"** avec une architecture **full .NET** :
- Le serveur MCP est un microservice .NET 8 Minimal API exposant les tools via REST :
  - `GET /tools/getSchema` → Retourne le schéma de la base (tables Sales, Production, Person, HumanResources)
  - `POST /tools/query` → Exécute une requête SQL validée avec guardrails stricts
  - `GET /health` → Healthcheck avec vérification de connexion SQL
- Les noms des tools (`getSchema`, `query`) sont conservés dans l'agent pour la clarté du pattern
- **Important** : L'API backend n'a jamais accès direct à SQL Server, tout passe par le serveur MCP .NET
- Le serveur MCP .NET utilise un compte SQL read-only (`mcp_ro`) avec permissions minimales

## Dépannage

### Le modèle Ollama n'est pas téléchargé
```bash
docker exec searchbar-ollama ollama pull qwen2.5:7b-instruct
```

### La base AdventureWorks n'est pas restaurée
- Vérifiez que `AdventureWorks2022.bak` est bien dans `sql/backup/`
- Vérifiez les logs SQL Server : `docker logs searchbar-sqlserver`
- Redémarrez le conteneur SQL Server si nécessaire

### L'API ne répond pas
- Vérifiez les healthchecks : `curl http://localhost:8080/health`
- Vérifiez les logs : `docker logs searchbar-api`
- Assurez-vous qu'Ollama et le serveur MCP .NET sont démarrés : `curl http://localhost:4000/health`

### Le frontend ne se connecte pas à l'API
- Vérifiez que `VITE_API_URL` pointe vers `http://localhost:8080` (pas `http://api:8080` car le navigateur ne peut pas accéder au réseau Docker)

## Notes techniques

- **Architecture full .NET** : Le serveur MCP est implémenté en .NET 8 Minimal API, utilisant `Microsoft.Data.SqlClient`
- Le sample est **minimal mais fonctionnel** : pas de gestion d'erreurs avancée, pas de streaming LLM
- Les fallbacks sont simples : si le parsing JSON échoue, une requête par défaut est exécutée via le serveur MCP
- Le `traceId` est affiché dans l'UI et passé au serveur MCP via le header `x-trace-id` pour le logging
- Les données sont retournées sous forme de `List<List<object?>>` (rows) pour simplicité
- Le serveur MCP .NET impose le paramétrage obligatoire (présence de `@` dans les requêtes SQL) pour éviter les injections SQL

## Licence

Ce sample est fourni à titre d'exemple pour accompagner l'article.
