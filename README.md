## Original Brief - Coding Assessment Tasks

### Intro
This is a URL shortener that has been created by a junior engineer. Your task is to review the solution, check that it works and find any errors they may have made as well as complete the fixes and TODOs listed below.

This solution has been pre-seeded with data in the database already.

Note that these are not necessarily in the order you will need to address them.

### Fixes

- **Fix Delete Behaviour:** The client has reported strange behaviour whenc clicking on delete on a URL, investigate and fix the issue
- **Generate Alias:** Implement the ```generateAlias``` function
- **UI Implementation:** Build out the UI to display the URLs on the main page

### TODO

- Add paging for for the retrieval of the URLs
- Sort URLs by their creation date
- Create the Docker commands to run the solution
- Replace this ReadMe with an appropriate one

---

## Changes and fixes implemented

- Fixed URL deletion behavior so the UI deletes the selected alias, refreshes the current page, and moves to the previous page if deleting the last item leaves the current page empty.
- Implemented secure random alias generation: generated aliases are 8 alphanumeric characters and use `RandomNumberGenerator`. The service retries up to five times if a generated alias collides with an existing unique database entry.
- Added custom aliases with validation. Aliases must be 2–64 letters, digits, or hyphens; `urls` is reserved case-insensitively. The frontend and proxy support ASCII only, while the API also accepts Unicode letters and digits. Duplicate custom aliases return `409 Conflict`.
- Implemented the URL list UI, including URL creation, deletion, and pagination controls.
- Added server-side pagination (default page 1, 10 items per page; page size maximum 100) and ordering by creation time, newest first, with a stable ID tie-breaker.
- Added Swagger XML documentation for endpoint behavior, parameters, responses, and model properties. Swagger UI is enabled in the API's Development environment.
- Added structured information logs for successful URL creation and deletion, and exception logging for unhandled server errors.

## Pull Requests detailing ToDo changes and fixes

**PR-1 - Implement shorten controller endpoint and bug fixes**

- Update the shorten controller to call the shorten service.
- Add typed exceptions for Invalid Alias and Duplicate Alias, tested on in the shorten controller method.
- Return 400 Bad Request for Invalid Alias and 409 Conflict for Duplicate Alias.
- Implemented alias generation logic, utilising a random generator with 8 alphanum sequence.
- Fix shorten service race condition, where concurrent requests could attempt to save the same alias.
- Fix bug in the delete method, where save was being called before removing the entity.
- Fix incorrect assertion of PermanentRedirect to Redirect in Get_Alias_ExistingAlias_Returns302WithLocation integration test.
- Remove commented out assertion of return status code in Post_Shorten_ValidRequest_Returns201WithShortUrl test.
- Add new integration test for Invalid Alias response.

**PR-2 - Implement Problem Details**

- Refactored the controller and exception middleware to return problem details for errors rather than the anonymous error object
- Updated the frontend code to be able to display the errors from problem details responses and from validation errors.
- Fixed frontend unit tests and commented out ones failing due to functionality that has not been implemented yet.
- Updated API metadata descriptors so that swagger gives an accurate representation of the API behaviour.

**PR-3 - Add URL table to frontend**

- Added UrlTable component to display the returned urls and expose the delete button for each.
- Uncommented the tests for UrlTable
- Add frontend validation that satisfies the frontend validation unit tests
- Uncomment tests for frontend validation

**PR4 - Add Pagination**

- Add server-side pagination for listing shortened URLs, updates the API and frontend to support paginated responses, and adds comprehensive tests for pagination behavior.
- The /urls endpoint now returns paginated results with metadata, and the frontend displays pagination controls for navigating between pages.
- Added PaginationRequest and UrlListResponse models to represent pagination parameters and paginated results, respectively.
- Split DTOS.CS class into individual class files
- Update existing tests and add new tests for the pagination functionality


**PR5 - Docker Compose and GitHub Actions pipeline**

- Added docker compose file for local testing in docker desktop
- Added github actions to build and deploy the images to my github repo
- Fixed an issue in the test file, highlighted by copilot

**PR6 - Code cleanup**

- Added additional documentation to swagger through the addition of XML summary documentation
- Added additional comments and clarifications to the codebase.
- Added additional logging for create and delete alias and changed the problem logging to log as debug rather than errors.
- Removed redundant wildcard from CORS allowed origins config.
- Updated Readme.md file


# Snip – URL Shortener

A full-stack URL shortener built with **C# / ASP.NET Core 8** (backend) and **React + TypeScript** (frontend), containerised with Docker.

---

## Architecture

```
frontend/      React + TypeScript (Vite)
backend/
  UrlShortener.Api/      ASP.NET Core 8 Web API + SQLite (EF Core)
  UrlShortener.Tests/    xUnit unit + integration tests
compose.yaml             Orchestrates both services locally
compose.portainer.yaml   Uses the published images for Portainer
```

The frontend proxies API calls through Nginx in production, so there are no CORS concerns once containerised. In development, Vite's dev server proxies to the local API.

---

## Build and run locally with Docker

Run these commands from the repository root with Docker and the Docker Compose plugin installed:

```sh
docker compose build
docker compose up -d
```

Or build and start in one step:

```sh
docker compose up --build -d
```

Open <http://localhost:8080>. The frontend is bound to `127.0.0.1:8080`; the API is reachable by the frontend through the Compose network and is not published directly to the host. The `sqlite-data` named volume preserves the database when containers are recreated.

To follow container logs or stop the stack:

```sh
docker compose logs -f
docker compose down
```

`docker compose down` keeps the database volume. Avoid `docker compose down -v` if you want to retain stored URLs.

---

## CI and container images

GitHub Actions builds and tests the backend and frontend on pull requests and pushes to `main`. After both test jobs pass, it builds both Docker images. Pull requests do not publish images; pushes to `main` publish these images to GitHub Container Registry, tagged with both `latest` and the commit SHA:

- `ghcr.io/<owner>/<repository>-backend`
- `ghcr.io/<owner>/<repository>-frontend`

Image names are lowercase. Publishing uses the workflow's automatically provided `GITHUB_TOKEN` with package write permission; no separate registry secret is required. Repository Actions settings must permit this token to write packages, and existing packages must grant this repository access. Package visibility and access can be managed in GitHub Packages.

### Portainer deployment

After the GitHub Actions workflow succeeds on a push to `main`, it publishes the backend and frontend images to GitHub Container Registry (GHCR). In Portainer, create a Stack using `compose.portainer.yaml` from this repository (or paste its contents into the stack editor). The stack pulls the `latest` images:

- `ghcr.io/chrism2001uk/tpx-impact-code-exercise-backend:latest`
- `ghcr.io/chrism2001uk/tpx-impact-code-exercise-frontend:latest`

If the GHCR packages are private, configure a registry in Portainer with credentials that can pull both images. Deploy or update the stack, then open `http://<docker-host>:8080`. Set the stack environment variable `PORT` to use a different host port. 

The API container is not directly exposed on the host, but its endpoints are reachable through the frontend’s Nginx proxy. The API has no authentication or ownership checks, so anyone with access can create or delete shortened URLs. 

Add appropriate access controls before exposing the service publicly. 

SQLite data is stored in the `sqlite-data` named volume; retain that volume when updating or redeploying if the data must be preserved.

For local image builds, use `docker compose up --build -d` with `compose.yaml` as described above.

---

## API reference

The API is documented by the controller's XML comments and response metadata. In Development, Swagger UI is available at `/swagger` when running the API directly.

| Method | Path | Description |
|--------|------|-------------|
| `POST` | `/shorten` | Create a shortened URL |
| `GET` | `/urls` | Return a page of shortened URLs |
| `GET` | `/{alias}` | Redirect to the full URL |
| `DELETE` | `/{alias}` | Delete a shortened URL |

### POST /shorten

Request body (`customAlias` is optional):

```json
{
  "fullUrl": "https://example.com/very/long/path",
  "customAlias": "my-alias"
}
```

`fullUrl` is required and must be a valid URL. Custom aliases must be 2–64 letters, digits, or hyphens; `urls` is reserved, case-insensitively. The frontend and proxy currently support ASCII aliases only. The API also accepts Unicode letters and digits; aligning these rules is noted as future work. If omitted, the API generates an 8-character random alphanumeric alias.

On success, returns `201 Created` with the created URL:

```json
{
  "alias": "my-alias",
  "fullUrl": "https://example.com/very/long/path",
  "shortUrl": "http://localhost:8080/my-alias"
}
```

Returns `400 Bad Request` for invalid request data or an invalid/reserved alias, `409 Conflict` if a custom alias is already taken, and `500 Internal Server Error` for an unexpected failure. Validation errors use `ValidationProblemDetails`; other API errors use `ProblemDetails`.

### GET /urls

Optional query parameters:

| Parameter | Default | Accepted range |
|-----------|---------|----------------|
| `page` | `1` | `1` or greater |
| `pageSize` | `10` | `1`–`100` |

Returns `200 OK` with a paginated response. Items are ordered newest first; a page beyond the available results has an empty `items` array.

```json
{
  "totalCount": 1,
  "page": 1,
  "pageSize": 10,
  "items": [
    {
      "alias": "my-alias",
      "fullUrl": "https://example.com/very/long/path",
      "shortUrl": "http://localhost:8080/my-alias"
    }
  ]
}
```

Invalid pagination values return `400 Bad Request`; unexpected failures return `500 Internal Server Error`.

### GET /{alias}

Returns `302 Found` with a redirect to the destination URL, or `404 Not Found` if the alias does not exist. Unexpected failures return `500 Internal Server Error`.

### DELETE /{alias}

Returns `204 No Content` when the URL is deleted, or `404 Not Found` if the alias does not exist. Unexpected failures return `500 Internal Server Error`.

---

## Design decisions & assumptions

**Persistence** — SQLite via EF Core. The database path is configurable through `DatabasePath`; Docker sets it to `/data/urlshortener.db` and mounts `/data` on the persistent `sqlite-data` volume.

**Alias validation** — Custom aliases must be 2–64 letters, digits, or hyphens; `urls` is reserved, case-insensitively. The frontend and proxy currently support ASCII aliases only. The API also accepts Unicode letters and digits; aligning these rules is noted as future work. The database also enforces alias uniqueness.

**Random alias generation** — When no custom alias is supplied, the API uses `System.Security.Cryptography.RandomNumberGenerator` to choose an 8-character alias from uppercase letters, lowercase letters, and digits. If the unique database constraint detects a collision, the service retries up to five times before returning an unexpected server error.

**Error handling** — ASP.NET Core model validation returns `ValidationProblemDetails` for invalid requests. Invalid/reserved aliases are returned as `400 Bad Request`, and duplicate custom aliases as `409 Conflict`. Global exception middleware logs unhandled exceptions and returns a generic `ProblemDetails` response with status `500`; it does not expose exception details to the client.

**Logging** — Successful URL creation and deletion are logged at Information level with the alias. Unhandled exceptions are logged with the request method and path. Destination URLs are not included in these application logs.

**Testing** — The backend has xUnit service and integration tests using SQLite in-memory databases. The frontend has React Testing Library component tests, service tests that mock `fetch`, and hook tests that mock the API service.

**Frontend** — Intentionally lightweight: a custom hook (`useUrlShortener`) owns all state and API interaction; components are purely presentational. No external state management library is needed at this scale.

**CORS** — Allowed origins are configured in `appsettings.json`. In the Docker Compose setup, the Nginx reverse proxy means the frontend and API appear on the same origin to the browser, so CORS is only relevant in local development.

# Additional Notes / Future Work

## Pagesize control in UI

I added support for passing the page size as a query paramater with a default value of 10 to the API.  I have not implemented this functionality in the frontend at the time of publishing due to time constraints, this could be added fairly easily as the API service in the frontend supports the passing of the pagesize query param, it would just need to be added to the UI.

## Incorrect request scheme when deployed behind proxy tunnel

Noticed that when accessed via a proxy in front of service, e.g. cloudflare, because the service constructs the alias URL using the request scheme, it can present the scheme as http:// as the service is internally hosted on http only.

Suggested fix would be to refactor to use a configured public endpoint. This could be provided as an environment variable in the deployment compose file.

## Mismatch in ASCII vs Unicode for alias validation

Nginx proxy and frontend validation only accepts ASCII, however the API validates the alias with char.IsLetterOrDigit which accepts unicode characters. 

Potential to create an alias with unicode characters via a direct call to the API which could not be forwarded by the proxy.

Suggested fix would be to replace isLetterOrDigit with specific ASCII sequence matching the nginx regex pattern.

## Observability

The deployment environment is currently unknown, so the application uses basic logging without a platform-specific telemetry configuration. For production, I would add OpenTelemetry instrumentation for distributed traces and metrics, alongside structured application logs with appropriate debug-level detail. If deployed to Azure, I would use Azure Monitor and Application Insights to collect and analyse this telemetry, with dashboards and alerts for service health and failures.
