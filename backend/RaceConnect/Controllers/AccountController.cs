using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using metiers;
using RaceConnect.DTO;
using RaceConnect.Data;
using Microsoft.EntityFrameworkCore;

namespace RaceConnect.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class AccountController : ControllerBase
    {
        private readonly UserManager<User> userManager;
        private readonly IConfiguration configuration;
        private readonly ApplicationDbContext context;

        public AccountController(
            UserManager<User> userManager,
            IConfiguration configuration,
            ApplicationDbContext context)
        {
            this.userManager = userManager;
            this.configuration = configuration;
            this.context = context;
        }

        // --------------------- REGISTER --------------------------
        [HttpPost("register")]
        public async Task<IActionResult> Register(RegisterDTO newUserDTO)
        {
            var existingUser = await userManager.FindByEmailAsync(newUserDTO.Email);
            if (existingUser != null)
                return BadRequest("User already exists");

            var user = new User
            {
                UserName = newUserDTO.Email,
                Email = newUserDTO.Email,
                FullName = newUserDTO.FullName,
                PhoneNumber = newUserDTO.PhoneNumber,
                Role = "Participant",
                Photo = newUserDTO.Photo
            };

            var result = await userManager.CreateAsync(user, newUserDTO.Password);
            if (result.Succeeded)
            {
                // Ajouter le rôle Participant par défaut
                await userManager.AddToRoleAsync(user, "Participant");
                return Ok("User created successfully");
            }

            return BadRequest(result.Errors);
        }

        // --------------------- REGISTER BY ADMIN (NOUVEAU) --------------------------
        [Authorize(Roles = "Admin")]
        [HttpPost("register-by-admin")]
        public async Task<IActionResult> RegisterByAdmin(CreateUserByAdminDTO newUserDTO)
        {
            var existingUser = await userManager.FindByEmailAsync(newUserDTO.Email);
            if (existingUser != null)
                return BadRequest("User already exists");

            var user = new User
            {
                UserName = newUserDTO.Email,
                Email = newUserDTO.Email,
                FullName = newUserDTO.FullName,
                PhoneNumber = newUserDTO.PhoneNumber,
                Role = newUserDTO.Role ?? "Participant",
                Photo = newUserDTO.Photo  // ✅ Ajout de la photo
            };

            var result = await userManager.CreateAsync(user, newUserDTO.Password);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            // Ajouter le rôle spécifié par l'admin
            var roleToAdd = newUserDTO.Role ?? "Participant";
            await userManager.AddToRoleAsync(user, roleToAdd);

            return Ok(new
            {
                message = "User created successfully",
                userId = user.Id
            });
        }

        // --------------------- LOGIN --------------------------
        [HttpPost("login")]
        public async Task<IActionResult> Login(LoginDTO loginDTO)
        {
            var user = await userManager.FindByEmailAsync(loginDTO.Email);

            if (user == null || !await userManager.CheckPasswordAsync(user, loginDTO.Password))
                return Unauthorized("Invalid credentials");

            var userRoles = await userManager.GetRolesAsync(user);

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.UserName),
                new Claim(ClaimTypes.NameIdentifier, user.Id),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            foreach (var userRole in userRoles)
            {
                claims.Add(new Claim(ClaimTypes.Role, userRole));
            }

            string primaryRole = userRoles.FirstOrDefault() ?? "Participant";

            var key = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(configuration["JWT:SecretKey"])
            );
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer: configuration["JWT:Issuer"],
                audience: configuration["JWT:Audience"],
                claims: claims,
                expires: DateTime.Now.AddHours(1),
                signingCredentials: creds
            );

            return Ok(new
            {
                token = new JwtSecurityTokenHandler().WriteToken(token),
                expiration = token.ValidTo,
                username = user.UserName,
                role = primaryRole
            });
        }

        // --------------------- UPDATE PROFILE avec changement de mot de passe --------------------------
        [Authorize]
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfile(UpdateProfileDTO updateDTO)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await userManager.FindByIdAsync(userId);

            if (user == null)
                return NotFound("User not found");

            // Mise à jour des informations de base
            user.FullName = updateDTO.FullName ?? user.FullName;
            user.PhoneNumber = updateDTO.PhoneNumber ?? user.PhoneNumber;
            user.Photo = updateDTO.Photo ?? user.Photo;

            var result = await userManager.UpdateAsync(user);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            // Changement de mot de passe si demandé
            if (!string.IsNullOrEmpty(updateDTO.CurrentPassword) &&
                !string.IsNullOrEmpty(updateDTO.NewPassword))
            {
                var passwordResult = await userManager.ChangePasswordAsync(
                    user,
                    updateDTO.CurrentPassword,
                    updateDTO.NewPassword
                );

                if (!passwordResult.Succeeded)
                {
                    return BadRequest(new
                    {
                        message = "Erreur lors du changement de mot de passe",
                        errors = passwordResult.Errors.Select(e => e.Description)
                    });
                }
            }

            return Ok("Profile updated successfully");
        }

        // --------------------- GET PROFILE (NOUVEAU) --------------------------
        // --------------------- GET PROFILE --------------------------
        [Authorize]
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfile()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
            var user = await userManager.FindByIdAsync(userId);

            if (user == null)
                return NotFound("User not found");

            return Ok(new
            {
                fullName = user.FullName,
                email = user.Email,
                phoneNumber = user.PhoneNumber,
                photo = user.Photo
            });
        }

        // --------------------- GET REGISTRATIONS --------------------------
        [Authorize]
        [HttpGet("registrations")]
        public async Task<IActionResult> GetRegistrations()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var registrations = await context.Registrations
                .Include(r => r.Event)
                .Where(r => r.UserId == userId)
                .Select(r => new
                {
                    r.Id,
                    r.EventId,
                    EventTitle = r.Event.Title,
                    EventDate = r.Event.DateTime,
                    r.BibNumber,
                    r.Status,
                    r.RegisteredAt
                })
                .ToListAsync();

            return Ok(registrations);
        }

        // --------------------- GET RESULTS --------------------------
        [Authorize]
        [HttpGet("results")]
        public async Task<IActionResult> GetResults()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            var results = await context.Results
                .Include(r => r.Event)
                .Where(r => r.UserId == userId)
                .Select(r => new
                {
                    r.Id,
                    r.EventId,
                    EventTitle = r.Event.Title,
                    r.FinishTime,
                    r.Rank,
                    r.Category
                })
                .ToListAsync();

            return Ok(results);
        }

        // --------------------- GET ALL USERS (Admin) --------------------------
        [Authorize(Roles = "Admin")]
        [HttpGet("users")]
        public async Task<IActionResult> GetAllUsers()
        {
            var users = await userManager.Users.ToListAsync();
            var result = new List<object>();

            foreach (var user in users)
            {
                var roles = await userManager.GetRolesAsync(user);

                result.Add(new
                {
                    id = user.Id,
                    fullName = user.FullName,
                    email = user.Email,
                    phoneNumber = user.PhoneNumber,
                    photo = user.Photo,
                    roles = roles
                });
            }

            return Ok(result);
        }

        // --------------------- UPDATE USER ROLE (Admin) --------------------------
        [Authorize(Roles = "Admin")]
        [HttpPut("users/{id}/role")]
        public async Task<IActionResult> UpdateUserRole(string id, [FromBody] string newRole)
        {
            var user = await userManager.FindByIdAsync(id);
            if (user == null)
                return NotFound("User not found");

            var currentRoles = await userManager.GetRolesAsync(user);
            await userManager.RemoveFromRolesAsync(user, currentRoles);

            await userManager.AddToRoleAsync(user, newRole);

            return Ok("Role updated successfully");
        }

        // --------------------- DELETE USER (Admin) --------------------------
        [Authorize(Roles = "Admin")]
        [HttpDelete("users/{id}")]
        public async Task<IActionResult> DeleteUser(string id)
        {
            var user = await userManager.FindByIdAsync(id);
            if (user == null)
                return NotFound("User not found");

            // Supprimer d'abord les données liées (Registrations et Results)
            // pour éviter la violation de contrainte FK
            var registrations = context.Registrations.Where(r => r.UserId == id);
            context.Registrations.RemoveRange(registrations);

            var results = context.Results.Where(r => r.UserId == id);
            context.Results.RemoveRange(results);

            await context.SaveChangesAsync();

            // Supprimer le user
            var result = await userManager.DeleteAsync(user);
            if (!result.Succeeded)
                return BadRequest(result.Errors);

            return NoContent();
        }
    }
}