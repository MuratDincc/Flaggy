# Contributing to Flaggy

Thank you for your interest in contributing to Flaggy! This document provides guidelines and instructions for contributing to the project.

## Prerequisites

- .NET 9.0 SDK or later
- Your favorite IDE (Visual Studio, VS Code, Rider, etc.)

## Code of Conduct

By participating in this project, you agree to abide by the [Code of Conduct](CODE_OF_CONDUCT.md).

## How to Contribute

1. Fork the repository
2. Create a new branch for your feature or bugfix
3. Make your changes
4. Write or update tests
5. Update documentation
6. Submit a pull request

## Development Setup

1. Clone the repository
```bash
git clone https://github.com/MuratDincc/Flaggy.git
cd Flaggy
```

2. Install dependencies
```bash
dotnet restore
```

3. Build the project
```bash
dotnet build
```

4. Run tests
```bash
dotnet test
```

## Coding Standards

- Follow C# coding conventions
- Use meaningful variable and method names
- Write clear and concise comments
- Keep methods small and focused
- Use appropriate access modifiers
- Follow SOLID principles
- Target .NET 9.0 features and capabilities
- Ensure database provider implementations follow the same patterns
- Use async/await for database operations
- Handle SQL injection prevention with parameterized queries

## Testing

- Write unit tests for new features
- Ensure all tests pass
- Maintain high test coverage
- Use appropriate test naming conventions
- Test with different database providers (PostgreSQL, MySQL, MS SQL, MongoDB)
- Test UI functionality across different browsers
- Verify migration scripts work correctly

## Documentation

- Update README.md for significant changes
- Update CHANGELOG.md following [Keep a Changelog](https://keepachangelog.com/) format
- Add or update examples in docs/examples
- Update API documentation in docs/api-reference
- Update provider-specific documentation if adding new database support
- Add migration guides for breaking changes
- Update mkdocs.yml navigation if adding new documentation pages

## Database Providers

When adding a new database provider:

1. Create a new project: `Flaggy.Provider.[DatabaseName]`
2. Implement `IFeatureFlagProvider` interface
3. Implement `IUserProvider` interface
4. Create migration classes following the existing pattern
5. Add extension method `Use[DatabaseName]()` to FlaggyOptions
6. Update dynamic provider loading in ServiceCollectionExtensions
7. Add tests for the new provider
8. Document the new provider in README.md and docs

## Pull Request Process

1. Ensure your code builds successfully
2. Run all tests and ensure they pass
3. Update documentation as needed
4. Update CHANGELOG.md with your changes
5. Submit a pull request with a clear description
6. Address any feedback or requested changes

## Release Process

1. Update version in all .csproj files
2. Update CHANGELOG.md (move unreleased to versioned section)
3. Create a new release tag (e.g., v0.2.0)
4. Build and publish NuGet packages:
   - Flaggy
   - Flaggy.Provider.PostgreSQL
   - Flaggy.Provider.MySQL
   - Flaggy.Provider.MsSql
   - Flaggy.Provider.MongoDB
5. Create GitHub release with changelog notes

## Questions?

If you have any questions, please open an issue or contact the maintainers. 