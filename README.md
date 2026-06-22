# Integration Platform (.NET 8)
An integration platform responsible for orchestrating operations (both synchronous and asynchronous) executed by external services. The project consists of a main REST API and a sample consuming microservice.

### Prerequisites
To run the project on your local environment, you will need:
* .NET 8.0 SDK
* Docker Desktop
* Your preferred IDE (Visual Studio, JetBrains Rider, or VS Code)

### Run Instructions
**Running via Docker Compose**
1. Open a terminal in the main project directory (where the `docker-compose.yml` file is located).
2. Build and run the containers using the command:
```bash
docker-compose up --build
```

Once successfully started, Swagger for the main API will be available at:
 http://localhost:5000/swagger

### Running Tests
To run the tests, navigate to the project's main Tests directory and execute:
```bash
dotnet test Tests.csproj
```