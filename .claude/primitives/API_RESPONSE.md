# API_RESPONSE

## ApiResponse<T> Wrapper Pattern

ყველა API response იხვევება `ApiResponse<T>`-ში.

### სტრუქტურა

```csharp
public class ApiResponse<T>
{
    public bool Success { get; set; }
    public T? Data { get; set; }
    public string? Message { get; set; }
    public Dictionary<string, string>? Errors { get; set; }

    public static ApiResponse<T> Ok(T data, string? message = null) => new()
    {
        Success = true, Data = data, Message = message
    };

    public static ApiResponse<T> Fail(string message, Dictionary<string, string>? errors = null) => new()
    {
        Success = false, Message = message, Errors = errors
    };
}
```

### Controller-ში გამოყენება

```csharp
// OkResponse helper
=> OkResponse(await _clientService.GetClientsAsync(filter));

// CreatedResponse helper
=> CreatedResponse(await _clientService.CreateClientAsync(request));

// Delete with message
return OkResponse(true, "კლიენტი წაიშალა");
```

### JSON Response Format

```json
{
  "success": true,
  "data": { "items": [...], "totalCount": 50, "page": 1, "pageSize": 20 },
  "message": null,
  "errors": null
}
```

### Error Response Format

```json
{
  "success": false,
  "data": null,
  "message": "ვალიდაციის შეცდომა",
  "errors": { "phone": "ტელეფონი სავალდებულოა" }
}
```

### არასწორი მაგალითი

```csharp
// არა - პირდაპირ object დაბრუნება
return Ok(client);

// არა - ხელით error response
return BadRequest(new { error = "not found" });

// არა - string response
return Ok("success");
```

## როდის გამოვიყენო?

ყოველთვის, როცა Controller response-ს აბრუნებ.
