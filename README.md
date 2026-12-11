# ChatRoom Legacy Code Exam

**Student:** Георги Жисов, 12В

Solution of the Software Engineering exam "Working with Legacy Code". The starting
point was the [ChatRoom-Legacy-Code-Exam](https://github.com/Nik-Sun/ChatRoom-Legacy-Code-Exam)
skeleton; this fork upgrades it to .NET 10, extracts a service layer, adds tests and
completes room membership management. The exam instructions are in
[docs/05.Working-with-Legacy-Code-Exam.docx](docs/05.Working-with-Legacy-Code-Exam.docx).

## Requirements

- **.NET 10 SDK** (10.0.100 or newer; tested with 10.0.401 and 10.0.405).
  `global.json` pins the 10.0 SDK band (`rollForward: latestFeature`).
- Visual Studio 2026 (or any IDE that supports .NET 10), or only the .NET CLI.
- SQL Server for running the web application: SQL Server Express LocalDB (default)
  or any local SQL Server instance. The tests do **not** need SQL Server.

## Local database setup

The application creates the `ChatRoom` database and its seed data on first start
(`Database.EnsureCreated()`); there are no migrations to apply.

The default connection string in `ChatRoom.WebApp/appsettings.json` targets LocalDB:

```text
Server=(localdb)\mssqllocaldb;Database=ChatRoom;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True
```

To use another instance (for example SQL Server Express), create
`ChatRoom.WebApp/appsettings.Local.json`. The file is git-ignored and loaded after
`appsettings.json`:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=.\\SQLEXPRESS;Database=ChatRoom;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
  }
}
```

`TrustServerCertificate=True` is needed because the SQL Server client used since
EF Core 7 encrypts connections by default, and local instances use a self-signed
certificate. User secrets (`dotnet user-secrets set "ConnectionStrings:DefaultConnection" "..."`)
work as well.

## Build, test and run

From the solution directory:

```text
dotnet restore ChatRoom.sln
dotnet build ChatRoom.sln
dotnet test ChatRoom.sln
dotnet run --project ChatRoom.WebApp
```

Open the URL printed by the application (`https://localhost:13369` or
`http://localhost:13370`). In Visual Studio, open `ChatRoom.sln`, set
`ChatRoom.WebApp` as the startup project and run it; run the tests from Test Explorer.

Demonstration accounts (the username is also the password):

| Username | Password |
| --- | --- |
| guest | guest |
| guest2 | guest2 |
| maria | maria |

`guest` owns "Our Journey to London", `guest2` owns "Informatics University Group",
and `maria` is not in any room, so she is the user to add with the new membership pages.

## What was changed

### Framework upgrade

- All five projects target `net10.0` (previously `net6.0`).
- Entity Framework Core, SQL Server, InMemory and ASP.NET Core Identity packages are
  aligned on **10.0.16**. Before, the InMemory provider was 7.0.0 while the rest were 6.0.11.
- Removed obsolete or unused packages: `Microsoft.AspNetCore.Identity` 2.2.0
  (the types come from the Identity EF Core package), `Microsoft.AspNetCore.Mvc.Razor.RuntimeCompilation`
  (never enabled), `Microsoft.VisualStudio.Web.CodeGeneration.Design` and `Moq` (unused);
  removed the obsolete `CopyRefAssembliesToPublishDirectory` property.
- Test packages updated: Microsoft.NET.Test.Sdk 18.13.0, NUnit 4.6.1,
  NUnit3TestAdapter 6.4.0, NUnit.Analyzers 4.15.0, coverlet.collector 10.1.1.
- Connection strings need `TrustServerCertificate=True` (see above).

### Service layer and async

- Models moved from `ChatRoom.WebApp/Models` to `ChatRoom.Services/Models`
  (`ChatRoom`, `Message`, `Home`, `User` namespaces). Views no longer receive
  `ChatUser` entities; the add/remove pages use a small `UserModel`.
- `ChatService`, `HomeService`, `MessageService` and `UserService` hold all database
  access and business logic; their interfaces are registered as scoped services.
  Controllers only use the interfaces, and keep validation, authorization checks
  and HTTP responses.
- Every database operation is asynchronous (`ToListAsync`, `FirstOrDefaultAsync`,
  `SaveChangesAsync`, ...) and controller actions are `async Task<IActionResult>`.
  No `Task.Run`, `.Result` or `.Wait()`.
- `Database.EnsureCreated()` used to run in the `DbContext` constructor, on every
  request. It now runs once at startup.

### Room membership management

- **Add User** lists only users who are not members of the room; posting adds the
  user once. Adding an existing member shows an error and changes nothing.
- **Remove User** (new view) lists the room's members except the owner; posting
  removes that membership only.
- Only the room owner can open or submit these pages. The checks run on the server,
  in the controller and again in `UserService`. Unknown rooms or users return 404,
  non-owners get 401, and the owner cannot remove themselves.
- After a change the owner is sent to the room page with a confirmation and the
  updated member list.

### Bugs fixed in the original code

- **Messages could be posted to any room.** `MessagesController.Create` did not check
  that the room exists or that the user is a member: any logged-in user could post
  into any room, and an unknown room id crashed with a database error. It now returns
  404 or 401, and `MessageService` refuses non-members as well.
- **`seedDb` flag ignored.** EF Core caches one model per context type, so whichever
  context was created first decided for the whole process whether the model contained
  seed data. A model cache key factory now keeps the seeded and unseeded models apart.
- **Seed data changed on every start.** The seeded users got new random ids and
  stamps each time the model was built. They now have fixed values.
- **Tests could share a database.** `TestDb` named the in-memory database after
  `DateTime.Now.Ticks`, which can repeat for tests created close together. It now
  uses a GUID. It also no longer blocks on `UserManager.CreateAsync(...).Wait()`:
  the test users are created directly with hashed passwords, and `new TestDb()`
  works as before.
- **Login and Register lost client-side validation after the upgrade.** Their
  scripts were loaded from `~/Identity/lib/...`; in the .NET 10 Identity UI package
  the unobtrusive validation script moved, so that path returned 404 and the
  production branch relied on the retired `ajax.aspnetcdn.com` CDN. Both pages now
  use the copies in the app's own `wwwroot/lib`.
- **Room page script error.** The scroll script on the room page threw an error
  when a room had no messages; `addClass.js` threw when the navbar toggle was used.
- **Malformed HTML** in the room page (`<p>` tags never closed) and in the form inputs.
- **Delete form** did not post the room id itself and relied on the URL; it now
  contains a hidden `Id` field.
- **Anti-forgery tokens** were generated by the forms but never validated by the MVC
  controllers; `AutoValidateAntiforgeryToken` is now applied globally. The logout
  form and room forms state `method="post"` explicitly.
- Smaller fixes: messages are shown in order, `ChatRoomUser` got its missing
  `ChatRoom` navigation, unused `using` directives were removed, and nullable warnings
  in the data model were fixed.

### Tests

`ChatRoom.Tests` (NUnit, EF Core InMemory via `TestDb`, no SQL Server needed) has
49 tests:

- `ChatServiceTests`: room details, creation (owner becomes a member), deletion
  (members and messages removed too), editing, unknown rooms.
- `HomeServiceTests`: a user's rooms, empty list, rooms a user was added to.
- `MessageServiceTests`: saving a message; non-members, unknown rooms and empty
  content are rejected.
- `UserServiceTests`: users to add and to remove, adding, removing, duplicate adds,
  non-owner attempts, unknown rooms and users, removing the owner.
- `ControllerAuthorizationTests`: server-side checks for posting messages, room
  details and member management, plus the add/remove flow end to end.
- `DataLayerTests`: regression tests for the seed data, the model cache and
  `TestDb` isolation.

## Source

Original teaching material: SoftUni / Software University, Software Engineering
course, Working with Legacy Code exam skeleton. The original ChatRoom project is at
<https://github.com/SoftUni/ChatRoom>. Existing third-party license files are kept
in `ChatRoom.WebApp/wwwroot/lib`.
