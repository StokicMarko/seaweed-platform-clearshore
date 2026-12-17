<div align="center">

# Clearshore
### Independent web platform for DESMI Seaweed

An independently branded, multilingual website and admin dashboard that lets a
non-technical team keep DESMI Seaweed's online presence up to date, behind a
review-before-publish approval workflow.

![Astro](https://img.shields.io/badge/Astro-FF5D01?logo=astro&logoColor=white)
![React](https://img.shields.io/badge/React-20232A?logo=react&logoColor=61DAFB)
![Blazor](https://img.shields.io/badge/Blazor-512BD4?logo=blazor&logoColor=white)
![.NET](https://img.shields.io/badge/.NET-512BD4?logo=dotnet&logoColor=white)
![Java](https://img.shields.io/badge/Java-ED8B00?logo=openjdk&logoColor=white)
![gRPC](https://img.shields.io/badge/gRPC-244c5a?logo=grpc&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-4169E1?logo=postgresql&logoColor=white)

</div>

## What this is

DESMI Seaweed is the business unit of the Danish marine equipment manufacturer
DESMI that builds floating mesh booms and removal units against sargassum on
Caribbean coastlines. Its solutions are deployed across twelve Caribbean
countries, yet online it exists only as a subsection of DESMI's much larger
corporate website. That content is not maintained on a regular schedule, and the
people responsible have no structured way to publish updates without bypassing
oversight or relying on outside technical help.

Clearshore gives DESMI Seaweed its own branded online presence and a controlled
way to maintain it. The public website presents the unit to its audience in three
languages, and a separate admin dashboard lets employees propose content that a
Main Admin reviews before anything goes live.

## Who uses it

| Role | Where | What they do |
|---|---|---|
| **Visitor** | Public website | Hotels, marinas, national maritime authorities and international NGOs reading about the solution and its installations |
| **Staff** | Admin dashboard | Employees who create and edit content, submitted as change requests rather than published directly |
| **Main Admin** | Admin dashboard | Reviews every request and decides what is published or rejected |

## Features

**Admin dashboard**
- Staff create and edit news, media, country figures and reference totals without outside technical help
- All content is written in English, Spanish and French
- Approval workflow: every change is a request that the Main Admin approves, declines or returns for correction
- Nothing reaches the public site without review

**Public website**
- Available in English, Spanish and French, with no interface text hardcoded in components
- Media gallery fed by the published content

**Planned for the public website**
- Interactive map of installations shown at country or city level, never exact coordinates
- News and updates, product information and contact
- Visual design and branding

## Screenshots

### Admin dashboard

**Staff: managing content.** Staff see the published news in all three
languages and can add, edit or delete items. Every change becomes a request
rather than going live directly.

![Manage news page](docs/screenshots/dashboard-news.png)

**Main Admin: reviewing a request.** The Main Admin sees who proposed the
change and the proposed content in English, Spanish and French, then returns,
declines or approves it.

![Request review page](docs/screenshots/dashboard-review.png)

## Architecture

The system is a three-tier application.

| Tier | Component | Technology |
|---|---|---|
| 1 | Public website for visitors | Astro with React islands |
| 1 | Admin dashboard for staff | Blazor Server |
| 2 | Business logic server exposing a REST API | .NET |
| 3 | Data server, reached over gRPC | Java (Spring Data JPA) |
| 3 | Database | PostgreSQL |

Both clients talk to the business logic server over REST. The business logic
server is the only component that talks to the data server, over gRPC. Business
rules live only in the .NET server; the Java server stores and reads data and
owns the uploaded files. The architecture is documented with C4 component
diagrams (level 3) generated from the main branch.

```text
Visitor --REST--+
                +-->  .NET business logic  --gRPC-->  Java data server  -->  PostgreSQL
Staff   --REST--+          (REST API)                 (files + data)
```

## Repository layout

| Folder | What it is |
|---|---|
| `database/` | `schema.sql`, `seed.sql` and `backfill_country_deployment.sql`; everything lives in the `sep3` schema |
| `proto/` | gRPC contracts, one file per service, compiled by both Maven and MSBuild |
| `data/` | Java data server: entities, Spring Data JPA repositories, gRPC services, mappers, file storage |
| `backend/` | .NET business logic: `Entities`, `RepositoryContracts`, `GrpcRepositories`, `Services`, `WebApi` |
| `shared/ApiContracts/` | DTOs shared by the WebApi and the dashboard |
| `dashboard/` | Blazor Server admin dashboard, one `IXService` and `HttpXService` per resource |
| `frontend/` | Astro public site: layouts, localized pages, components, API client, i18n, types |

## Running locally

Requires PostgreSQL, the .NET SDK, a JDK (with IntelliJ or Maven), and Node.js 22.23.4 or newer.

1. **Database.** Create a PostgreSQL database named `sep3`, then run
   `database/schema.sql` and `database/seed.sql` on it.
2. **Data server.** Set the environment variables `DB_URL` (a JDBC URL, e.g.
   `jdbc:postgresql://localhost:5432/sep3?currentSchema=sep3`), `DB_USER` and `DB_PASSWORD`. Then open
   `data/` in IntelliJ and run `DataApplication`, or run
   `mvn -f data/pom.xml spring-boot:run` from the repository root. It serves gRPC
   on port 9090 and stores uploaded files in `data/media-files/`. To see the demo
   images, copy `database/demo/stored-files/*` into `data/media-files/` once
   (see `database/demo/README.md`).
3. **Business logic server.** `dotnet run --project backend/WebApi --launch-profile http`
   serves the REST API on http://localhost:5242. `backend/WebApi/WebApi.http` has
   a request for every endpoint.
4. **Dashboard.** `dotnet run --project dashboard --launch-profile http` serves
   http://localhost:5094.
5. **Public site.** In `frontend/`, run `npm install` once, then `npm run dev`
   for http://localhost:4321. Set `BACKEND_URL` if the API is not on
   http://localhost:5242.

Use the `http` launch profiles: the `https` ones redirect, and Node does not
trust the .NET development certificate.

## Process

The project follows the Unified Process (Inception, Elaboration, Construction,
Transition) and is managed with Scrumban: fixed-length sprints with planning,
standups and retrospectives, combined with work-in-progress limits and a visual
board.

## Team

Developed as the 3rd semester project (SEP3) in Software Technology Engineering
at VIA University College, Horsens.

- Adrian Mikkel Escartin Lam
- Alexandru Potfalean
- Marina Montserrat Chavez Egas
- Marko Stokic
