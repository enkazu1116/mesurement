using MeasurementSystemAPI;
using MeasurementSystemAPI.Helper;
using MeasurementSystemAPI.Models.Database;
using MeasurementSystemAPI.Models.Dto;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace MeasurementSystemAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class MRolesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MRolesController> _logger;

        public MRolesController(ApplicationDbContext context, ILogger<MRolesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/MRoles/
        [HttpGet("roles")]
        public async Task<ActionResult<List<RoleDto>>> GetRoles()
        {
            Log.LogCallRequest(this, _logger);

            var roles = await _context.MRoles
            .Where(r => r.DeleteFlag == false)
            .OrderBy(r => r.Id)
            .Select(x => new RoleDto
            {
                Id = x.Id,
                Name = x.Name == "ROLE_MANAGER" ? "管理者" : "作業者",
            })
            .ToListAsync();

            if (roles == null)
            {
                return NotFound();
            }

            return Ok(roles);
        }
    }
}
