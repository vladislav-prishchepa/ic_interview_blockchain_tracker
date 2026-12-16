# IC interview task (BlockCypher tracker)

A simple service which periodically scraps blockchain info snapshots from [BlockCypher](https://www.blockcypher.com/dev/bitcoin/#blockchain), stores them in its own PostgreSQL and provides REST API to query recorded snapshot history.

The service listens 2 different HTTP (plaintext) ports (configurable):
* 5000 - APIs for public consumers or another services
* 5002 - management and observability API (metrics, health checks, probes, **swagger**)

Application endpoints:

* POST http://localhost:5000/api/v1/blockchain_info/bitcoin/track_now - triggers chain data fetch and returns blockchain state snapshot after it's saved into DB
* POST http://localhost:5000/api/v1/blockchain_info/bitcoin/history - fetch Bitcoin chain snapshot history
* POST http://localhost:5000/api/v1/blockchain_info/dash/track_now - the same for Dash chains
* POST http://localhost:5000/api/v1/blockchain_info/dash/history
* POST http://localhost:5000/api/v1/blockchain_info/litecoin/track_now - the same for Litecoin chains
* POST http://localhost:5000/api/v1/blockchain_info/litecoin/history
* POST http://localhost:5000/api/v1/blockchain_info/ethereum/track_now - the same for Ethereum chains
* POST http://localhost:5000/api/v1/blockchain_info/ethereum/history

Each blockchain type has it's own API models set.

Management endpoints:

* GET http://localhost:5002/swagger - Swagger and Swagger UI
* GET http://localhost:5002/metrics - metrics in Prometheus format
* GET http://localhost:5002/health - HealthCheck method for tools like zabbix, provides detailed JSON report 
* GET http://localhost:5002/k8s/liveness - liveness probe for k8s
* GET http://localhost:5002/k8s/readiness - readiness probe for k8s
* GET http://localhost:5002/k8s/startup - startup probe for k8s

All endpoints currently allow anonymous access.

## Local run

Requires .NET 11 SDK to build and run.

There's 2 ways to launch this service locally:

* using Microsoft Aspire-based `AppHost` project, it automatically deploys PostgreSQL in Docker container, applies DB schema migrations, runs the service and provides some UI for a basic observability
* run project `Service` with prepared PostgreSQL instance (incl. migration scripts run)

In both cases the app uses configuration file [appsettings.json](src/Service/appsettings.json) in `Service`'s project directory.

## Implementation notes

### Platform

Library `Infrastructure` is not considered as a production-ready platform, but it demonstrates several important concepts without overloading the context of the problem being solved with excessive detail:

* application/management port split: it's much more difficult to expose internal management APIs unintentionally when they are segregated by different TCP ports. Also it allows to have completely different middleware chain for these two pipelines. Swagger also lives in management pipeline as it usually should be internal
* plaintext HTTP listening without TLS configuration support: it's better to add TLS layer in ingress/load balancer layer or using ePBF if end-to-end TLS matters. HTTP/3 is not considered as must-have feature in most services as it usually matters for edge APIs with mobile clients.
* for PostgreSQL interaction (in ADO.NET way) platform provides additional abstraction layer with `PostgreSqlContextOwner` (which holds DB connection and transaction) and `PostgreSqlContextContext` (which allows to create DB commands but doesn't allow to access to the connection) types. This allows to design clean repositories which use only `PostgreSqlContextContext` types (so they can't commit transaction, open additional connection or implicitly read from async replica instead of primary db server), and orchestrator services which use `PostgreSqlContextOwner` to enforce required data consistency and atomic changes. Platform also provides 2 different interfaces for primary and relpica connections (even replica server is the same as primary) to have 2 independent connection pools, which helps CQRS a lot in terms of essential features stability (high read-only RPS won't deplete background worker's connection pool). These abstractions also allows to implement advanced observability (like detecting outgoing HTTP call while holding DB connection) and command interceptors, but this is well beyond the scope of the problem at hand so not implemented in this repo
* single-line JSON output for logging - it's much easier to process them in infrastructure layer
* DB migrations run outside service startup, applies new migration scripts ordered using incremental versioning. A real-world migrator is way more complicated then implemented in `Migrator` project (for instance, to support concurrent index creation and, as result, migration failure recovery as it's not a single transaction anymore), but it should be OK for the demonstration
* service versioning using [nbgv](https://github.com/dotnet/nerdbank.gitversioning), it works automatically for every commit (manual usage only to create release branches and release tags), bakes git metadata into assemblies and allows to use it in observability

### BlockCypher tracker resilience

This service won't work well in multiple replicas as every replica will process the same blockchain set - there's no any leader election / sharding mechanism. But for the problem at hand multi-replica scenario seems excessive:
* extremely low outgoing RPS due to strict rate limiting
* rate limits kicks even harder if we need to scrape data recursively (e.g. fetch transaction data) with a lot of N+1 and paging. Most likely additional data scraping will never happen

Given these limitations, the service does not implement neither fast retries on BlockCypher's 5xx errors nor circuit breaker. 

Any unexpected exception for any chain tracker will trigger service's restart - this behavior prevents silent partial-dead state when a subset of workers won't recover until service restarted by any other reason. 
 
### Monitoring

Application provides some important metrics, like BlockCypher's API call results counters, internal queue processing timings and per-chain last known block height. It allows to implement alerts on infrastructure level (like Prometheus alerts). So there isn't any in-app health check that observe BlockCypher API success ratio or something like that.

## Next steps

* unit, integration and functional tests
* public API authentication and authorization with Basic credentials
* public API rate limits
