# Jumball API

A .NET 10.0 Web API built with **Dapper** and **MySQL** (using Stored Procedures) for user registration, OTP verification, authentication, and profile management.

## Tech Stack
- **.NET 10.0 Web API**
- **MySQL** (with Dapper & MySqlConnector)
- **JWT Authentication**
- **Stored Procedures** (`sp_GetUserByEmailOrPhone`, `sp_RegisterUser`, `sp_RegisterUserOtpVerify`, etc.)

## Prerequisites
- [.NET 10.0 SDK](https://dotnet.microsoft.com/)
- MySQL Server (e.g., XAMPP / MySQL Workbench)

## Project Setup

### 1. Clone the repository
```bash
git clone [https://github.com/Deepak061996/jumball_api.git](https://github.com/Deepak061996/jumball_api.git)
cd jumball_api
