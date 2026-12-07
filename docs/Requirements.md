# Summary

An application for managing categorized reviews and watchlists

# Requirements

- Application should allow review management (list, details, add, update, delete):
  - Title
  - Category
  - Summary
  - Rating (0/5-star system)
  - Pros/Cons
  - Details (according to the category)
- Application should support category management (list, details, add, update, delete):
  - Series
  - Movies
  - Books
  - Games
  - POIs
- Application should support `Watchlist` functionality (list, details, add, update, delete, convert to review):
  - Title
  - Category
  - Release Date?
- Application should allow search based on title, summary, etc
- Application should have easy to use UI
- Application should authorize/authenticate users based on credentials

# ERD Representation

```
+-------------------+       
|       User        |       
+-------------------+       
| - id (PK)         | 1     
| - username        |-------|
| - password        |       |
| - email           |       |
| - role            |       |
| - created_at      |       |
| - updated_at      |       |
+-------------------+       |
        | 1                 |
        |                   |   
        | *                 | *
+-------------------+       +-------------------+
|      Review       |       |    Watchlist      |
+-------------------+       +-------------------+
| - id (PK)         | 1     | - id (PK)         |
| - title           |       | - title           |
| - summary         |       | - release_date    |
| - rating          |       | - created_at      |
| - pros            |       | - updated_at      |
| - cons            |       | - user_id (FK)    |
| - details         |       | - category_id (FK)|
| - created_at      |       +-------------------+
| - updated_at      |
| - user_id (FK)    |
| - category_id (FK)|
+-------------------+ 
        | *
        |
        | 1
+-------------------+
|      Category     |
+-------------------+
| - id (PK)         |
| - name            |
| - description     |
+-------------------+
```
