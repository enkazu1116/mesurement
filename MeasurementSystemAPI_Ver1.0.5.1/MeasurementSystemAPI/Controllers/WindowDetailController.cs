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
using System.Security.Claims;
using System.Security.Policy;
using System.Threading.Tasks;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace MeasurementSystemAPI.Controllers
{
    [Authorize]
    [Route("api/[controller]")]
    [ApiController]
    public class WindowDetailController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<WindowDetailController> _logger;

        private string OperatorName =>
            User?.Identity?.Name
            ?? User?.FindFirst("username")?.Value
            ?? User?.FindFirst(ClaimTypes.Name)?.Value
            ?? "system";

        public WindowDetailController(ApplicationDbContext context, ILogger<WindowDetailController> logger)
        {
            _context = context;
            _logger = logger;
        }

        // GET: api/WindowDetailController
        [HttpGet("getwindowdetail")]
        public async Task<ActionResult<TWindowDetail>> GetWindowDetail(int windowNumberId)
        {
            Log.LogCallRequest(this, _logger);

            var windowNumber = await _context.MWindowNumbers
            .Where(w => w.Id == windowNumberId)
            .Select(w => w.WindowNumber).FirstOrDefaultAsync();

            var windowDetail = await _context.TWindowDetails
            .Where(w => w.WindowNumberId == windowNumberId)
            .Select(x => new WindowDetailDto
            {
                Id = x.Id,
                WindowNumber = windowNumber,
                WindowNumberId = x.WindowNumberId,
                Manufacturer = x.Manufacturer,
                ModelNumber = x.ModelNumber,
                FrameEstimate = x.FrameEstimate,
                WindowType1 = x.WindowType1,
                GTypeMesh1 = x.GTypeMesh1,
                W1 = x.W1,
                Vertical1 = x.Vertical1,
                WindowType2 = x.WindowType2,
                GTypeMesh2 = x.GTypeMesh2,
                W2 = x.W2,
                Vertical2 = x.Vertical2,
                WindowType3 = x.WindowType3,
                GTypeMesh3 = x.GTypeMesh3,
                W3 = x.W3,
                H1 = x.H1,
                CrescentBelow = x.CrescentBelow,
                NakasanAbove = x.NakasanAbove,
                ExternalHeight = x.ExternalHeight,
                InternalShiftBottom = x.InternalShiftBottom,
                FloorHeight = x.FloorHeight,
                BottomAngleAppearance = x.BottomAngleAppearance,
                ThreeWayAngleAppearance = x.ThreeWayAngleAppearance,
                ShojiInnerSash = x.ShojiInnerSash,
                InternalMemberGap = x.InternalMemberGap,
                InternalShiftLeft = x.InternalShiftLeft,
                InternalShiftTop = x.InternalShiftTop,
                InternalShiftRight = x.InternalShiftRight,
                InternalPictureFrameFunction = x.InternalPictureFrameFunction,
                Nd11 = x.Nd11,
                Nd12 = x.Nd12,
                ExternalShiftLeft = x.ExternalShiftLeft,
                ExternalShiftTop = x.ExternalShiftTop,
                ExternalShiftRight = x.ExternalShiftRight,
                Chin = x.Chin,
                ChinSlope = x.ChinSlope,
                VentilationFanWithSmallWindow = x.VentilationFanWithSmallWindow,
                WacAc = x.WacAc,
                ExternalGrid = x.ExternalGrid,
                BaggageStatus = x.BaggageStatus,
                Remarks = x.Remarks,
                UpdateUser = x.UpdateUser,
                UpdateDateTime = x.UpdateDateTime,
                H2 = x.H2,
                H3 = x.H3,
                Transom = x.Transom,
                Direction = x.Direction,
                ExternalShiftBottomFrameTop = x.ExternalShiftBottomframeTop,
                ExternalShiftBottomFrameBottom = x.ExternalShiftBottomframeBottom,
                GdUp = x.GdUp,
                GdBottom = x.GdWateredgeOverhang,
                GdLeft = x.GdLeft,
                GdRight = x.GdRight,
                GdWateredgeOverhang = x.GdWateredgeOverhang,
                GdWateredgeEaves = x.GdWateredgeEaves,
                Wm = x.Wm,
                An = x.An,
                Nh1 = x.Nh1,
                Nh2 = x.Nh2,
                Nh3 = x.Nh3,
                Gh1 = x.Gh1,
                Gh2 = x.Gh2,
                Gh3 = x.Gh3,
                Nw1 = x.Nw1,
                Nw2 = x.Nw2,
                Nw3 = x.Nw3,
                Gw1 = x.Gw1,
                Gw2 = x.Gw2,
                Gw3 = x.Gw3,
                ExternalShiftBottom = x.ExternalShiftBottom,
                Nd21 = x.Nd21,
                Nd22 = x.Nd22,
                Nd31 = x.Nd31,
                Nd32 = x.Nd32,
                Nd41 = x.Nd41,
                Nd42 = x.Nd42,
            })
            .FirstOrDefaultAsync();

            if (windowDetail == null)
            {
                return NotFound();
            }

            return Ok(windowDetail);
        }

        // PUT api/<WindowDetailController>/5
        [HttpPut("edit-windowdetail")]
        public async Task<IActionResult> EditWindowDetail(WindowDetailDto dto)
        {
            //_context.Entry(windowDetail).State = EntityState.Modified;

            try
            {
                Log.LogCallRequest(this, _logger);

                var windowDetail = await _context.TWindowDetails
                    .Where(x => x.Id == dto.Id)
                    .FirstOrDefaultAsync();

                if (windowDetail == null)
                {
                    return NotFound();
                }

                windowDetail.Manufacturer = dto.Manufacturer;
                windowDetail.ModelNumber = dto.ModelNumber;
                windowDetail.FrameEstimate = dto.FrameEstimate; ;
                windowDetail.WindowType1 = dto.WindowType1;
                windowDetail.GTypeMesh1 = dto.GTypeMesh1;
                windowDetail.W1 = dto.W1;
                windowDetail.Vertical1 = dto.Vertical1;
                windowDetail.WindowType2 = dto.WindowType2;
                windowDetail.GTypeMesh2 = dto.GTypeMesh2;
                windowDetail.W2 = dto.W2;
                windowDetail.Vertical2 = dto.Vertical2;
                windowDetail.WindowType3 = dto.WindowType3;
                windowDetail.GTypeMesh3 = dto.GTypeMesh3;
                windowDetail.W3 = dto.W3;
                windowDetail.H1 = dto.H1;
                windowDetail.CrescentBelow = dto.CrescentBelow;
                windowDetail.NakasanAbove = dto.NakasanAbove;
                windowDetail.ExternalHeight = dto.ExternalHeight;
                windowDetail.InternalShiftBottom = dto.InternalShiftBottom;
                windowDetail.FloorHeight = dto.FloorHeight;
                windowDetail.BottomAngleAppearance = dto.BottomAngleAppearance;
                windowDetail.ThreeWayAngleAppearance = dto.ThreeWayAngleAppearance;
                windowDetail.ShojiInnerSash = dto.ShojiInnerSash;
                windowDetail.InternalMemberGap = dto.InternalMemberGap;
                windowDetail.InternalShiftLeft = dto.InternalShiftLeft;
                windowDetail.InternalShiftTop = dto.InternalShiftTop;
                windowDetail.InternalShiftRight = dto.InternalShiftRight;
                windowDetail.InternalPictureFrameFunction = dto.InternalPictureFrameFunction;
                windowDetail.Nd11 = dto.Nd11;
                windowDetail.Nd12 = dto.Nd12;
                windowDetail.ExternalShiftLeft = dto.ExternalShiftLeft;
                windowDetail.ExternalShiftTop = dto.ExternalShiftTop;
                windowDetail.ExternalShiftRight = dto.ExternalShiftRight;
                windowDetail.Chin = dto.Chin;
                windowDetail.ChinSlope = dto.ChinSlope;
                windowDetail.VentilationFanWithSmallWindow = dto.VentilationFanWithSmallWindow;
                windowDetail.WacAc = dto.WacAc;
                windowDetail.ExternalGrid = dto.ExternalGrid;
                windowDetail.BaggageStatus = dto.BaggageStatus;
                windowDetail.Remarks = dto.Remarks;
                windowDetail.UpdateUser = dto.UpdateUser;
                windowDetail.UpdateDateTime = dto.UpdateDateTime;
                windowDetail.H2 = dto.H2;
                windowDetail.H3 = dto.H3;
                windowDetail.Transom = dto.Transom;
                windowDetail.Direction = dto.Direction;
                windowDetail.ExternalShiftBottomframeTop = dto.ExternalShiftBottomFrameTop;
                windowDetail.ExternalShiftBottomframeBottom = dto.ExternalShiftBottomFrameBottom;
                windowDetail.GdUp = dto.GdUp;
                windowDetail.GdLeft = dto.GdLeft;
                windowDetail.GdRight = dto.GdRight;
                windowDetail.GdWateredgeOverhang = dto.GdWateredgeOverhang;
                windowDetail.GdWateredgeEaves = dto.GdWateredgeEaves;
                windowDetail.Wm = dto.Wm;
                windowDetail.An = dto.An;
                windowDetail.Nh1 = dto.Nh1;
                windowDetail.Nh2 = dto.Nh2;
                windowDetail.Nh3 = dto.Nh3;
                windowDetail.Gh1 = dto.Gh1;
                windowDetail.Gh2 = dto.Gh2;
                windowDetail.Gh3 = dto.Gh3;
                windowDetail.Nw1 = dto.Nw1;
                windowDetail.Nw2 = dto.Nw2;
                windowDetail.Nw3 = dto.Nw3;
                windowDetail.Gw1 = dto.Gw1;
                windowDetail.Gw2 = dto.Gw2;
                windowDetail.Gw3 = dto.Gw3;
                windowDetail.ExternalShiftBottom = dto.ExternalShiftBottom;
                windowDetail.Nd21 = dto.Nd21;
                windowDetail.Nd22 = dto.Nd22;
                windowDetail.Nd31 = dto.Nd31;
                windowDetail.Nd32 = dto.Nd32;
                windowDetail.Nd41 = dto.Nd41;
                windowDetail.Nd42 = dto.Nd42;

                DateTime dateTime = DateTime.Now;
                windowDetail.UpdateDateTime = dateTime;
                windowDetail.UpdateUser = OperatorName;

                await _context.SaveChangesAsync();
            }
            catch (DbUpdateConcurrencyException)
            {
                return BadRequest();
            }

            return NoContent();

        }

        // DELETE api/<WindowDetailController>/5
        [HttpDelete("{id}")]
        public void Delete(int id)
        {
        }

        private bool WindowDetailExists(int id)
        {
            return _context.TWindowDetails.Any(e => e.Id == id);
        }


    }
}
