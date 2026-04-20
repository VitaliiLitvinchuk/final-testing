# Lab 21: Hospital Patient Management System

## Overview
A hospital management system built with .NET 10 and PostgreSQL. 

The application exposes REST APIs to manage Patients, Doctors, and Medical Records, enforcing specific business validations (valid blood types, DOB constraints, appointment dates).

## Testing Capabilities
- **Unit Tests:** Validates core domain and validation logic. Uses InMemory DB.
- **Integration Tests:** Verifies API endpoint functionality using `WebApplicationFactory` and AutoFixture.
- **Database Tests:** Validates PostgreSQL database constraints (Foreign keys, Unique records, cascade deletes) using `Testcontainers.PostgreSql`, spinning up realistic Docker databases for testing.
- **Load and Performance Tests:** Full deployment of environment locally using `docker-compose`, followed by a comprehensive data seeding phase (10,000+ entities) and k6 stressing.

## Running Tests
Run unit, integration, and database tests:
```bash
dotnet test Hospital.slnx
```

Run k6 performance tests (requires Docker):
```bash
chmod +x run-tests.sh
./run-tests.sh
```

1§