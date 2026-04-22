# Mall API Reference

## 1. Overview

- Project: `Mall API`
- Stack: `ASP.NET Core Web API + PostgreSQL + EF Core + ASP.NET Identity + JWT`
- Base URL: `http://localhost:5025`
- Swagger: `http://localhost:5025/swagger`
- Prefix: `/api`

This project uses a frontend/backend split architecture. The Blazor client calls the API through `HttpClient`, and the API reads/writes data from PostgreSQL.

---

## 2. Authentication

### 2.1 Auth scheme

The API uses `JWT Bearer Token`.

After login succeeds, include the token in the request header:

```http
Authorization: Bearer <your-jwt-token>
```

### 2.2 Protected endpoints

These endpoints require authentication:

- `GET /api/cart`
- `POST /api/cart/items`
- `PATCH /api/cart/items/{productId}`
- `DELETE /api/cart/items/{productId}`
- `GET /api/favorites`
- `POST /api/favorites/{productId}`
- `DELETE /api/favorites/{productId}`

### 2.3 Public endpoints

These endpoints allow anonymous access:

- `POST /api/auth/register`
- `POST /api/auth/login`
- `GET /api/products`

> Note: when the user is not logged in, `GET /api/products` always returns `isFavorite = false`.

---

## 3. Common rules

### 3.1 Error payload

Business errors usually return this shape:

```json
{
  "message": "error message"
}
```

### 3.2 Paging

Product and favorite catalogs use backend paging:

- `page` starts from `1`
- fixed `pageSize = 8`
- page size is not configurable from the client

### 3.3 Categories

Current supported categories:

- `????`
- `????`
- `????`
- `????`
- `????`
- `????`
- `????`

### 3.4 Price filters

Catalog endpoints support:

- `minPrice`
- `maxPrice`

Validation rules:

- prices cannot be below `0`
- `minPrice` cannot be greater than `maxPrice`

---

## 4. Main DTOs

### 4.1 AuthResponse

```json
{
  "token": "string",
  "expiresAtUtc": "2026-04-03T16:00:00Z",
  "user": {
    "id": "string",
    "userName": "string",
    "email": "string"
  }
}
```

### 4.2 ProductDto

```json
{
  "id": "guid",
  "name": "3-6?????????",
  "category": "????",
  "description": "?? 6 ????????????????????????",
  "price": 169.0,
  "stock": 28,
  "imageUrl": "/images/products/storybook-bedtime-box.png",
  "isFeatured": true,
  "isFavorite": false
}
```

### 4.3 ProductCatalogPageDto

```json
{
  "items": [ProductDto],
  "categories": ["????", "????", "????"],
  "selectedCategory": "????",
  "page": 1,
  "pageSize": 8,
  "totalCount": 24,
  "totalPages": 3
}
```

### 4.4 CartItemDto

```json
{
  "productId": "guid",
  "productName": "3-6?????????",
  "category": "????",
  "imageUrl": "/images/products/storybook-bedtime-box.png",
  "unitPrice": 169.0,
  "quantity": 2,
  "stock": 28,
  "lineTotal": 338.0
}
```

### 4.5 CartDto

```json
{
  "cartId": "guid",
  "userId": "string",
  "items": [CartItemDto],
  "totalQuantity": 2,
  "totalAmount": 338.0,
  "updatedAtUtc": "2026-04-03T16:00:00Z"
}
```

---

## 5. Auth endpoints

### 5.1 Register

- Method: `POST`
- Path: `/api/auth/register`
- Auth: `No`

#### Request body

```json
{
  "userName": "Ada",
  "email": "ada@mall.local",
  "password": "MallDemo123"
}
```

#### Success

- `200 OK`
- returns `AuthResponse`

#### Possible errors

- `400 Bad Request` - username, email, or password is empty
- `400 Bad Request` - email format is invalid
- `400 Bad Request` - password does not satisfy Identity rules
- `409 Conflict` - email already exists

### 5.2 Login

- Method: `POST`
- Path: `/api/auth/login`
- Auth: `No`

#### Request body

```json
{
  "email": "ada@mall.local",
  "password": "MallDemo123"
}
```

#### Success

- `200 OK`
- returns `AuthResponse`

#### Possible errors

- `400 Bad Request` - email or password is empty
- `401 Unauthorized` - invalid email or password

---

## 6. Product endpoints

### 6.1 Get products

- Method: `GET`
- Path: `/api/products`
- Auth: `Optional`

#### Query parameters

| Name | Type | Required | Description |
|---|---|---:|---|
| `category` | string | No | category name; empty means `????` |
| `keyword` | string | No | fuzzy match on product name, category, or description |
| `minPrice` | decimal | No | minimum price |
| `maxPrice` | decimal | No | maximum price |
| `page` | int | No | page number, default `1` |

#### Example

```http
GET /api/products?category=????&keyword=??&minPrice=100&maxPrice=200&page=1
```

#### Success

- `200 OK`
- returns `ProductCatalogPageDto`

#### Notes

- unknown category returns an empty list with `200 OK`
- page size is always `8`
- when authenticated, favorite flags are populated based on the current user

#### Possible errors

- `400 Bad Request` - price below zero
- `400 Bad Request` - `minPrice > maxPrice`

---

## 7. Favorite endpoints

### 7.1 Get favorites

- Method: `GET`
- Path: `/api/favorites`
- Auth: `Yes`

#### Query parameters

Same as `GET /api/products`.

#### Success

- `200 OK`
- returns `ProductCatalogPageDto`

#### Possible errors

- `401 Unauthorized` - token missing or invalid
- `400 Bad Request` - invalid price range

### 7.2 Add favorite

- Method: `POST`
- Path: `/api/favorites/{productId}`
- Auth: `Yes`

#### Path parameters

| Name | Type | Required | Description |
|---|---|---:|---|
| `productId` | guid | Yes | target product id |

#### Success

- `204 No Content`

#### Notes

- repeated favorite requests do not create duplicate rows

#### Possible errors

- `401 Unauthorized` - token missing or invalid
- `404 Not Found` - product does not exist

### 7.3 Remove favorite

- Method: `DELETE`
- Path: `/api/favorites/{productId}`
- Auth: `Yes`

#### Success

- `204 No Content`

#### Notes

- removing a non-existing favorite still returns `204 No Content`

---

## 8. Cart endpoints

### 8.1 Get cart

- Method: `GET`
- Path: `/api/cart`
- Auth: `Yes`

#### Success

- `200 OK`
- returns `CartDto`

#### Notes

- if the current user has no cart yet, the backend creates an empty cart automatically

### 8.2 Add cart item

- Method: `POST`
- Path: `/api/cart/items`
- Auth: `Yes`

#### Request body

```json
{
  "productId": "82d56468-9321-4638-b8e9-a6d70d2def11",
  "quantity": 1
}
```

#### Success

- `200 OK`
- returns updated `CartDto`

#### Business rules

- `quantity` must be greater than `0`
- missing product returns `404`
- out-of-stock product cannot be added
- if the product already exists in cart, quantity is merged
- merged quantity cannot exceed stock

#### Possible errors

- `400 Bad Request` - quantity must be greater than `0`
- `400 Bad Request` - out of stock
- `400 Bad Request` - quantity exceeds stock
- `404 Not Found` - product does not exist
- `401 Unauthorized` - token missing or invalid

### 8.3 Update cart item quantity

- Method: `PATCH`
- Path: `/api/cart/items/{productId}`
- Auth: `Yes`

#### Request body

```json
{
  "quantity": 3
}
```

#### Success

- `200 OK`
- returns updated `CartDto`

#### Business rules

- if `quantity <= 0`, the item is removed
- updated quantity cannot exceed stock
- if the product is not in the cart, returns `404`

### 8.4 Remove cart item

- Method: `DELETE`
- Path: `/api/cart/items/{productId}`
- Auth: `Yes`

#### Success

- `200 OK`
- returns updated `CartDto`

#### Notes

- if the item is not present, the current cart is returned without error

---

## 9. Suggested integration flow

1. Start PostgreSQL
2. Start `Mall.Api`
3. Open Swagger and test login first
4. Use the token to test products, favorites, and cart endpoints
5. Start `Mall.Client` and verify the full UI flow

Recommended scenario:

1. Login and get JWT
2. Call `GET /api/products`
3. Call `POST /api/favorites/{productId}`
4. Call `POST /api/cart/items`
5. Call `PATCH /api/cart/items/{productId}`
6. Call `GET /api/cart`

---

## 10. Endpoint summary

| Module | Method | Path | Auth |
|---|---|---|---|
| Auth | POST | `/api/auth/register` | No |
| Auth | POST | `/api/auth/login` | No |
| Products | GET | `/api/products` | No |
| Favorites | GET | `/api/favorites` | Yes |
| Favorites | POST | `/api/favorites/{productId}` | Yes |
| Favorites | DELETE | `/api/favorites/{productId}` | Yes |
| Cart | GET | `/api/cart` | Yes |
| Cart | POST | `/api/cart/items` | Yes |
| Cart | PATCH | `/api/cart/items/{productId}` | Yes |
| Cart | DELETE | `/api/cart/items/{productId}` | Yes |
