# Ideon Roadmap

## Alpha Version

* **Features:**
  * Simple UI
  * Post creation with templates ("Imagine an app where...", "Imagine a game in which...")
  * Categories for ideas (Games, Apps, Art, etc.)
  * Commenting on posts

## Beta Version

* **Features:**
  * Improved UI
  * User signup & basic profiles
  * Idea status toggles ("Looking for a Builder", "In Progress")
  * Builder outreach & collaboration requests

## Final Release

* **Features:**
  * Showcase hub for built/finished projects
  * Activity feed & post follow notifications
  * Idea rating system
  * Basic moderation & spam protection

## 1. Project Setup

* [x] Create GitHub repository
* [x] Clone repository locally
* [x] Initialize ASP.NET Core Web API
* [x] Initialize React + Vite frontend
* [x] Configure Git workflow
* [x] Add project documentation
* [x] Configure branch protection
* [x] Configure CI

## 2. Database

* [x] Design database schema
* [x] Configure PostgreSQL
* [x] Add Entity Framework Core
* [x] Create database context
* [x] Create initial migrations
* [x] Create database tables
* [x] Seed basic categories

## 3. Backend

* [x] Create User entity
* [x] Create Idea entity
* [x] Create Category entity
* [x] Create Rating entity
* [x] Create Comment entity
* [x] Create CollaborationRequest entity
* [x] Configure entity relationships
* [x] Implement DTOs
* [x] Implement services
* [x] Implement REST API endpoints
* [x] Add validation
* [x] Add error handling
* [x] Add authentication and authorization
* [x] Add backend tests

## 4. Frontend

* [x] Create application layout
* [x] Create navigation
* [x] Create home page
* [x] Create ideas list
* [x] Create idea details page
* [x] Create idea creation form
* [x] Create authentication pages
* [x] Create comments UI
* [x] Create rating UI
* [x] Create collaboration UI
* [x] Connect frontend to backend API
* [x] Add frontend validation
* [x] Add frontend tests

## 5. Integration

* [x] Connect React frontend with ASP.NET Core API
* [x] Connect API with PostgreSQL
* [x] Add backend integration tests
* [ ] Test complete user flows in the deployed environment
* [ ] Fix remaining integration issues
* [ ] Improve error handling

## 6. Deployment

* [ ] Configure production environment
* [ ] Configure environment variables
* [ ] Deploy backend
* [ ] Deploy frontend
* [ ] Configure production database
* [ ] Test deployed application

## 7. Finalization

* [x] Improve UI/UX
* [x] Add project documentation
* [x] Add database and testing documentation
* [ ] Publish complete API documentation
* [ ] Add screenshots
* [ ] Perform final testing
* [ ] Prepare project presentation

## Collaboration Requests

* Users can submit a collaboration request for an idea that is looking for a builder.
* Users cannot request collaboration on their own ideas.
* Duplicate requests for the same idea are rejected.
* Idea authors can view incoming requests.
* Idea authors can accept or reject pending requests.
* Only the author of the associated idea can change a request status.
* Processed requests cannot be changed again.

## Idea Discovery

* Ideas are loaded from the backend API.
* Users can filter ideas by category.
* Users can search by title, description, author, and category.
* Users can sort ideas by creation date or title.
* Empty, loading, and error states are displayed.
