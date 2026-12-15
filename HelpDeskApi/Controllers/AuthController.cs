namespace HelpDeskApi.Controllers;
using Microsoft.AspNetCore.Mvc;
using HelpDeskApi.Services;
using static HelpDeskApi.Dtos.AuthDtos;

[ApiController] //attribute of Web API:- 1.Automatic Model Validation 2. modal binding 3.need to use route.
[Route("/[controller]")]
public class AuthController : ControllerBase // ControllerBase it is build in aspcore class
{
    //readonly :- cannot resign after constructor.it is variable that stores reference.
    private readonly IAuthService _authService; 

    public AuthController(IAuthService authService)
    {
        _authService = authService; // u will get the obj    of AuthService(from program.cs) and its ref. is stored in _authService.
    }

    [HttpPost("register")]
    public async Task<IActionResult> Register(RegisterDto dto)
    {
        var result = await _authService.RegisterAsync(dto);
        if (result == null)
            return BadRequest("Email already registered.");

        return Ok(result);
    }

    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginDto dto)
    {
        var result = await _authService.LoginAsync(dto);
        if (result == null)
            return Unauthorized("Invalid email or password.");

        return Ok(result);
    }
}

