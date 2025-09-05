# DeepBone Backend API

A comprehensive ASP.NET Core Web API for AI-powered bone analysis system built with Clean Architecture principles.

## Features

- **Authentication & Authorization**: JWT-based authentication with role-based access control  
- **Case Management**: Upload, analyze, and manage bone scan cases
- **AI Analysis**: Automated bone analysis with confidence scoring
- **Patient Management**: Comprehensive patient information tracking
- **Notifications**: Real-time notification system
- **Support System**: Built-in support ticket management
- **Analytics Dashboard**: Comprehensive analytics and reporting
- **File Storage**: Secure file upload and management
- **Audit Logging**: Complete activity logging with Serilog

## Project Structure

```
deepbone_backend/
├── API/
│   └── Controllers/          # Web API controllers
├── Application/
│   ├── DTOs/                # Data Transfer Objects
│   └── Services/            # Business logic services
├── Domain/
│   └── Entities/            # Domain models
├── Infrastructure/
│   ├── Db/                  # Database context and configurations
│   ├── Storage/             # File storage services
│   └── External/            # External service integrations
└── Properties/              # Launch settings
```

## Getting Started

### Prerequisites

- .NET 8.0 SDK
- PostgreSQL database
- Visual Studio 2022 or VS Code

### Installation

1. Clone the repository
2. Update the connection string in `appsettings.json`
3. Run the following commands:

```bash
dotnet restore
dotnet ef database update
dotnet run
```

### Database Setup

1. Install PostgreSQL
2. Create a database named `deepbone_db`
3. Update the connection string in `appsettings.json`
4. Run `dotnet ef database update` to create the schema

### Configuration

Update the following settings in `appsettings.json`:

- **ConnectionStrings:DefaultConnection**: Your PostgreSQL connection string
- **Jwt:Key**: A secure JWT signing key (at least 32 characters)
- **Jwt:Issuer**: Your API issuer name
- **Jwt:Audience**: Your frontend application URL

## API Endpoints

### Authentication
- `POST /api/auth/register` - Register new user
- `POST /api/auth/login` - User login
- `POST /api/auth/change-password` - Change password
- `GET /api/auth/profile` - Get user profile

### Cases
- `POST /api/cases/upload` - Upload new X-ray case
- `GET /api/cases/{id}` - Get case by ID
- `GET /api/cases/my-cases` - Get user's cases
- `POST /api/cases/{id}/analyze` - Trigger bone analysis
- `PUT /api/cases/{id}/status` - Update case status
- `DELETE /api/cases/{id}` - Delete case

### Analytics
- `GET /api/analytics/dashboard` - Get dashboard summary
- `GET /api/analytics/cases` - Get case analytics
- `GET /api/analytics/users` - Get user analytics (Admin only)
- `GET /api/analytics/performance` - Get performance analytics

### Notifications
- `GET /api/notifications` - Get user notifications
- `GET /api/notifications/unread-count` - Get unread count
- `PUT /api/notifications/{id}/mark-read` - Mark notification as read
- `PUT /api/notifications/mark-all-read` - Mark all as read

### Support
- `POST /api/support/tickets` - Create support ticket
- `GET /api/support/tickets` - Get user tickets
- `GET /api/support/tickets/{id}` - Get ticket by ID
- `PUT /api/support/tickets/{id}/status` - Update ticket status (Admin only)

### Settings
- `GET /api/settings/user-preferences` - Get user preferences
- `PUT /api/settings/user-preferences` - Update user preferences
- `GET /api/settings/system-info` - Get system information (Admin only)

## Technology Stack

- **Framework**: ASP.NET Core 8.0
- **Database**: PostgreSQL with Entity Framework Core
- **Authentication**: JWT Bearer tokens
- **Documentation**: Swagger/OpenAPI
- **Logging**: Serilog
- **Architecture**: Clean Architecture pattern

## Security Features

- JWT-based authentication
- Role-based authorization (User, Doctor, Admin)
- Password hashing
- CORS configuration
- Input validation
- Secure file upload

## Contributing

1. Follow Clean Architecture principles
2. Write unit tests for new features
3. Update API documentation
4. Follow coding standards and best practices

## License

This project is licensed under the MIT License.