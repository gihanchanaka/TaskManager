using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using TaskManagerAPI.Data;
using TaskManagerAPI.DTOs;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class UsersController : ControllerBase
    {
        private readonly TaskDbContext _context;
        public UsersController(TaskDbContext context)
        {
            _context = context;
        }

        [HttpPost]
        [Route("register")]
        public async Task<IActionResult> Register([FromBody] RegisterDto input)
        {
            if (string.IsNullOrWhiteSpace(input.Username) || string.IsNullOrWhiteSpace(input.Password))
                return BadRequest("Username and password are required.");

            if (await _context.Users.AnyAsync(u => u.Username == input.Username))
                return Conflict("Username already exists.");

            var user = new User
            {
                Username = input.Username,
                PasswordHash = BCrypt.Net.BCrypt.HashPassword(input.Password)
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { message = "User registered successfully." });
        }

        [HttpPost("login")]
        public async Task<IActionResult> Login()
        {
            if (!Request.Headers.ContainsKey("Authorization"))
                return Unauthorized();

            var authHeader = Request.Headers["Authorization"].ToString();
            var encoded = authHeader.Replace("Basic ", "");
            var decoded = System.Text.Encoding.UTF8.GetString(System.Convert.FromBase64String(encoded));
            var parts = decoded.Split(':');
            var username = parts[0];
            var password = parts[1];

            var user = await _context.Users.SingleOrDefaultAsync(u => u.Username == username);
            if (user == null || !BCrypt.Net.BCrypt.Verify(password, user.PasswordHash))
                return Unauthorized("Invalid credentials");

            return Ok(new { user = user.Username });
        }

        //[HttpGet("login")]
        //[Microsoft.AspNetCore.Authorization.Authorize]
        //public IActionResult Login()
        //{
        //    return Ok(new { user = User.Identity?.Name });
        //}
    }
}
