# Ideon Testing Roadmap

## Backend

| Component | Unit Tests | Integration Tests |
| --- | --- | --- |
| AuthController | DONE | TODO |
| AuthService | DONE | TODO |
| CategoryController | DONE | DONE |
| CategoryService | DONE | TODO |
| IdeasController | DONE | DONE |
| IdeaService | DONE | TODO |
| CommentsController | DONE | DONE |
| CommentService | DONE | TODO |
| RatingController | DONE | TODO |
| RatingService | DONE | TODO |
| CollaborationRequestsController | DONE | DONE |
| CollaborationRequestService | DONE | TODO |
| CollaborationRequestProcessingGuard | DONE | TODO |
| UsersController | DONE | TODO |
| ExceptionHandlingMiddleware | DONE | TODO |
| PaginationExtensions | DONE | TODO |

## Frontend

| Component | Tests |
| --- | --- |
| MainPage | DONE |
| IdeaDetails | DONE |
| CreateIdea | DONE |
| Login | DONE |
| IncomingRequests | TODO |
| CollaborationChat | TODO |
| CategorySelect | TODO |
| Navbar | TODO |
| ProfilePage | TODO |

## Coverage

- Backend line coverage: MEASURED WITH COVERLET - REPORT NOT RECORDED HERE
- Backend branch coverage: MEASURED WITH COVERLET - REPORT NOT RECORDED HERE
- Frontend line coverage: AVAILABLE THROUGH `npm run test:coverage`
- Frontend branch coverage: AVAILABLE THROUGH `npm run test:coverage`

## Remaining Work

- Add integration tests for authentication and users
- Add integration tests for ratings
- Add frontend tests for incoming collaboration requests and collaboration chat
- Add frontend tests for category selection, navigation, and public profiles
- Add end-to-end tests for complete user flows