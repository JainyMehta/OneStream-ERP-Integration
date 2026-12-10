
# OneStream ERP Integration Framework

## Overview

A production-oriented ERP file conversion and integration
framework built using ASP.NET Core Web API and OneStream.

The solution enables users to upload ERP files through a
OneStream dashboard, convert them into a standardized CSV
format, and load financial data using native OneStream
Workflow and Data Management processes.

## Technology Stack

- ASP.NET Core Web API
- C#
- OneStream
- VB.NET Business Rules
- Postman
- Git and GitHub

## Implementation Roadmap

| Milestone | Description | Status |
|---|---|---|
| M1 | End-to-End Working POC - CSV and XLSX | In Progress |
| M2 | Universal Multi-format Conversion | Pending |
| M3 | Validation, Authentication and Security | Pending |
| M4 | Enterprise Batch Management | Pending |
| M5 | Advanced Enterprise Capabilities | Pending |

## Current Implementation

- Controller-based Web API
- Global exception handling
- Health endpoint
- File upload and download endpoint
- Request size restriction
- Binary file integrity verification

## Available API Endpoints

| Method | Endpoint | Description |
|---|---|---|
| GET | /api/health | Application health check |
| POST | /api/files/echo | File transfer verification |

## Running Locally

    dotnet restore
    dotnet build
    dotnet run

Default development URL:

    http://localhost:5090

## Architecture

OneStream Dashboard
    -> Dashboard Extender Business Rule
    -> ASP.NET Core Web API
    -> File Conversion Engine
    -> Standardized CSV
    -> OneStream Workflow
    -> Finance Cube

## Current Development Task

Implement SourceRecord and StandardERPRecord models,
followed by the parser interface and CSV parser.

## Security Notice

This project is currently a training POC.
Use synthetic financial data only.
Do not expose unauthenticated endpoints publicly.

## Documentation

Project scope, solution architecture and technical
handover documents are maintained in the docs directory.
