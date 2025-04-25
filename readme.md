
# Digital Defender

#### Overview
This project is a web portal featuring a frontend and a backend, with MongoDB as the database. The solution leverages Entity Framework (EF) for migrations and seeding the database. The application is containerized using Docker Compose to streamline the setup and deployment process.

#### Prerequisites
- Docker and Docker Compose
- .NET SDK

#### Installation

1. Build and run the containers:

	```sh
	docker-compose -p digital-defender -f docker-compose.yml up -d
	```
	
	This command will start the application along with the MongoDB container.
	
2. Initialize the database (if not already seeded):
The application uses EF migrations and seeding. Upon running the containers, the database will automatically check for any migrations that need to be applied and will seed the data if necessary.

3. Access the application:
The frontend can be accessed via http://localhost:5500

### Database Setup

The application uses MongoDB for data storage. Entity Framework (EF) is used for database migrations and seeding. On application startup, EF will ensure that the database is created, migrations are applied, and the seed data is inserted if the database is empty.
