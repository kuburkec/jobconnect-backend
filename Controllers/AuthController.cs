using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using backend.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;

namespace JobPlatform.backend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class AuthController : ControllerBase
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IConfiguration _config;

        public AuthController(
            UserManager<ApplicationUser> userManager,
            RoleManager<IdentityRole> roleManager,
            IConfiguration config)
        {
            _userManager = userManager;
            _roleManager = roleManager;
            _config = config;
        }

        [HttpPost("register")]
        [AllowAnonymous]
        public async Task<IActionResult> Register([FromBody] RegisterDto model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            ApplicationUser user = new()
            {
                UserName = model.Email,
                Email = model.Email,
                UserType = model.UserType
            };

            IdentityResult result = await _userManager.CreateAsync(user, model.Password);
            if (!result.Succeeded)
            {
                return BadRequest(result.Errors);
            }

            if (!await _roleManager.RoleExistsAsync(model.UserType))
            {
                _ = await _roleManager.CreateAsync(new IdentityRole(model.UserType));
            }

            _ = await _userManager.AddToRoleAsync(user, model.UserType);
            return Ok(new { message = "User registered successfully" });
        }

        [HttpPost("login")]
        [AllowAnonymous]
        public async Task<IActionResult> Login([FromBody] LoginDto model)
        {
            ApplicationUser? user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null || !await _userManager.CheckPasswordAsync(user, model.Password))
            {
                return Unauthorized(new { message = "Invalid email or password" });
            }

            string token = await GenerateJwtToken(user);
            return Ok(new { token, userType = user.UserType, email = user.Email });
        }

        private async Task<string> GenerateJwtToken(ApplicationUser user)
        {
            string jwtKey = _config["Jwt:Key"] ?? "STRICTLY_32_CHARACTER_LONG_KEY_HERE!!";
            SymmetricSecurityKey key = new(Encoding.ASCII.GetBytes(jwtKey));
            IList<string> roles = await _userManager.GetRolesAsync(user);

            List<Claim> claims = new()
            {
                new(ClaimTypes.NameIdentifier, user.Id),
                new(ClaimTypes.Email, user.Email!),
            };

            foreach (string role in roles)
            {
                claims.Add(new(ClaimTypes.Role, role));
            }

            JwtSecurityToken token = new(
                claims: claims,
                expires: DateTime.UtcNow.AddDays(7),
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        [HttpGet("my-applications")]
        [Authorize(Roles = "Candidate")]
        public async Task<IActionResult> GetMyApplications()
        {
            string? userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            // user lookup removed because the value was assigned but never used
            return Ok(new List<object>());
        }
    }

    public record RegisterDto(string Email, string Password, string UserType);
    public record LoginDto(string Email, string Password);
}