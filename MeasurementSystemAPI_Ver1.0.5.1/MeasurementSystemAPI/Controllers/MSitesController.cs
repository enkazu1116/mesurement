using MeasurementSystemAPI;
using MeasurementSystemAPI.Helper;
using MeasurementSystemAPI.Models.Database;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;

namespace MeasurementSystemAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class MSitesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MSitesController> _logger;

        private string OperatorName =>
            User?.Identity?.Name
            ?? User?.FindFirst("username")?.Value
            ?? User?.FindFirst(ClaimTypes.Name)?.Value
            ?? "system";

        public MSitesController(ApplicationDbContext context, ILogger<MSitesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/MSites/
        [HttpGet("sites-customer")]
        public async Task<ActionResult<List<MSite>>> GetSitesOfCustomer(int customerId)
        {
            List<SiteViewModel>? sites = null;
            try
            {
                Log.LogCallRequest(this, _logger);

                // ユーザID取得 (ClaimsPrincipalから取得)
                if (!User.TryGetUserId(out var userId))
                {
                    return BadRequest("invalid user id");
                }


                if (User.IsInRole("admin"))
                {   // 管理者の場合、全ての現場情報を返す
                    sites = await _context.MSites
                        .Where(s => s.CustomerId == customerId && s.DeleteFlag == false)
                        .OrderBy(s => s.Code)
                        .Select(x => new SiteViewModel
                        {
                            Id = x.Id,
                            Code = x.Code ?? "-",
                            Name = x.Name,
                            Complete = x.Complete,
                            UpdateDateTime = x.UpdateDateTime.ToString("yyyy/MM/dd HH:mm:ss")
                        }).ToListAsync();
                }
                else
                {   // 作業者の場合、割当てされた現場情報のみを返す
                    var assign = await _context.MAssignments
                        .Where(a => a.UserId == userId! && a.DeleteFlag == false)
                        .Select(a => a.SiteId)
                        .ToListAsync();

                    if (assign == null || assign.Count == 0)
                    {
                        return NotFound("割当てられた現場情報がありません。");
                    }

                    sites = await _context.MSites
                        .Where(s => s.CustomerId == customerId && s.DeleteFlag == false &&
                               assign.Contains(s.Id))
                        .OrderBy(s => s.Code)
                        .Select(x => new SiteViewModel
                        {
                            Id = x.Id,
                            Code = x.Code ?? "",
                            Name = x.Name ?? "",
                            Complete = x.Complete,
                            UpdateDateTime = x.UpdateDateTime.ToString("yyyy/MM/dd HH:mm:ss")
                        }).ToListAsync();
                }

                if (sites == null)
                {
                    return NotFound();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
            }

            return Ok(sites);
        }

        // POST: api/MSites
        [HttpPost("add-site")]
        public async Task<ActionResult<bool>> AddSite(int customerId, string? siteCode, string? siteName)
        {
            try
            {
                Log.LogCallRequest(this, _logger);

                if (string.IsNullOrEmpty(siteName))
                {
                    _logger.LogError("siteName is Null or Empty");
                    return BadRequest("現場名が指定されていません。");
                }

                // 追加する棟情報を作成
                MSite? addSite = new MSite
                {
                    CustomerId = customerId,
                    Name = siteName,
                    Code = siteCode,
                    DeleteFlag = false,
                    InsertUser = OperatorName,
                    InsertDateTime = DateTime.Now,
                    UpdateUser = OperatorName,
                    UpdateDateTime = DateTime.Now,
                    Complete = false
                };

                _context.Add(addSite);
                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest(ex.Message);
            }

            return Ok("success");
        }

        // PUT: api/MSites/
        [HttpPut("edit-site")]
        public async Task<ActionResult<bool>> EditSite(SiteViewModel model)
        {
            MSite? target;
            try
            {
                Log.LogCallRequest(this, _logger);

                target = await _context.MSites
                    .Where(s => s.Id == model.Id && s.DeleteFlag == false)
                    .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest(ex.Message);
            }

            if (target == null)
            {
                return NotFound();
            }

            DateTime dateTime = DateTime.Now;
            target.Name = model.Name;
            target.Code = model.Code;
            target.UpdateUser = OperatorName;
            target.UpdateDateTime = dateTime;
            target.Complete = model.Complete;

            await _context.SaveChangesAsync();

            return Ok("success");
        }

        // PUT: api/MSites/
        [HttpPut("delete-site")]
        public async Task<ActionResult<bool>> DeleteSite(int id)
        {
            MSite? target;
            try
            {
                Log.LogCallRequest(this, _logger);

                target = await _context.MSites
                    .Where(s => s.Id == id && s.DeleteFlag == false)
                    .FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex.Message);
                return BadRequest(ex.Message);
            }

            if (target == null)
            {
                return NotFound($"該当するデータがありません。");
            }

            target.DeleteFlag = true;
            DateTime dateTime = DateTime.Now;
            target.UpdateUser = OperatorName;
            target.UpdateDateTime = dateTime;

            await _context.SaveChangesAsync();

            return Ok("success");
        }

    }
}
