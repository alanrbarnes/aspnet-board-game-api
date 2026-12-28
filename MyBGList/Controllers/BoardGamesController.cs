using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MyBGList.Attributes;
using MyBGList.DTO;
using MyBGList.Models;
using MyBGList.Constants;
using System.ComponentModel.DataAnnotations;
using System.Linq.Dynamic.Core;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;

namespace MyBGList.Controllers
{
    [Route("[controller]")]
    [ApiController]
    public class BoardGamesController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<BoardGamesController> _logger;

        private readonly IMemoryCache _memoryCache;
        public BoardGamesController(ILogger<BoardGamesController> logger, 
                                    ApplicationDbContext context,
                                    IMemoryCache memoryCache)
        {
            _logger = logger;
            _context = context;
            _memoryCache = memoryCache;
        }

        [HttpGet (Name = "GetBoardGames")]
        [HttpGet("/")]
        [ResponseCache(CacheProfileName = "Client-120")] //added
        //[ResponseCache(Location = ResponseCacheLocation.Any, Duration = 60)]
        public async Task<RestDTO<BoardGame[]>> Get(
                [FromQuery] RequestDTO<BoardGameDTO> input)
        {
            _logger.LogInformation(CustomLogEvents.BoardGamesController_Get, "Get method started.");
            var query = _context.BoardGames.AsQueryable();
            if (!string.IsNullOrEmpty(input.FilterQuery))
                query = query.Where(b => b.Name.Contains(input.FilterQuery));
            

            // var recordCount = await query.CountAsync();  //moved out of the return in the method
            // BoardGame[]? result = null;  //new
            (int recordCount, BoardGame[]? result) dataTuple = (0, null);
            // dataTuple.recordCount = 5;


            var cacheKey = $"{input.GetType()}--{JsonSerializer.Serialize(input)}";  //new
            // if (!_memoryCache.TryGetValue<BoardGame[]>(cacheKey, out result))  //new
            if (!_memoryCache.TryGetValue(cacheKey, out dataTuple))  //new
            {
                dataTuple.recordCount = await query.CountAsync();
                query = query //moved inside if
                    .OrderBy($"{input.SortColumn} {input.SortOrder}")
                    .Skip(input.PageIndex * input.PageSize)
                    .Take(input.PageSize);
                dataTuple.result = await query.ToArrayAsync();  //new
                _memoryCache.Set(cacheKey, dataTuple, new TimeSpan(0, 0, 30));  //new
            }

            return new RestDTO<BoardGame[]>()
            {
                //Data = await query.ToArrayAsync(), //moved to cache if condition
                Data = dataTuple.result!, //new, use cache
                PageIndex = input.PageIndex,
                PageSize = input.PageSize,
                RecordCount = dataTuple.recordCount,
                Links = new List<LinkDTO> {
                new LinkDTO(
                    Url.Action(
                        null,
                        "BoardGames",
                        new { input.PageIndex, input.PageSize },
                        Request.Scheme)!,
                    "self",
                    "GET"),
                }
            };
        }

        [HttpPost(Name = "UpdateBoardGame")]
        [ResponseCache(NoStore = true)]
        public async Task<RestDTO<BoardGame?>> Post(BoardGameDTO model)
        {
            var boardgame = await _context.BoardGames
                 .Where(b => b.Id == model.Id)
                 .FirstOrDefaultAsync();

            if (boardgame != null)
            {
                if (!string.IsNullOrEmpty(model.Name))
                {
                    boardgame.Name = model.Name;
                }
                if (model.Year.HasValue && model.Year.Value > 0)
                {
                    boardgame.Year = model.Year.Value;
                }
                if (model.MinPlayers.HasValue && model.MinPlayers.Value > 0)
                {
                    boardgame.MinPlayers = model.MinPlayers.Value;
                }
                if (model.MaxPlayers.HasValue && model.MaxPlayers.Value > 0)
                {
                    boardgame.MaxPlayers = model.MaxPlayers.Value;
                }
                if (model.PlayTime.HasValue && model.PlayTime.Value > 0)
                {
                    boardgame.PlayTime = model.PlayTime.Value;
                }
                if (model.MinAge.HasValue && model.MinAge.Value > 0)
                { 
                    boardgame.MinAge = model.MinAge.Value; 
                }

                boardgame.LastModifiedDate = DateTime.Now;
                _context.BoardGames.Update(boardgame);
                await _context.SaveChangesAsync();
            };

            return new RestDTO<BoardGame?>()
            {
                Data = boardgame,
                Links = new List<LinkDTO>
                {
                    new LinkDTO(
                        Url.Action(null, "BoardGames", null, Request.Scheme)!,
                        "self", "POST"),
                }
            };
        }

        [HttpDelete(Name = "DeleteBoardGame")]
        [ResponseCache(NoStore = true)]
        //public async Task<RestDTO<BoardGame?>> Delete(int[] id)
        public async Task<RestDTO<BoardGame[]>> Delete([FromQuery] int[] ids)
        {
            var boardgames = await _context.BoardGames
                .Where(b => ids.Contains(b.Id))
                .ToArrayAsync();


            _context.BoardGames.RemoveRange(boardgames);
            await _context.SaveChangesAsync();

            return new RestDTO<BoardGame[]>()
            {
                Data = boardgames,
                Links = new List<LinkDTO>
                {
                    new LinkDTO(
                            Url.Action(
                                null,
                                "BoardGames",
                                ids,
                                Request.Scheme)!,
                            "self",
                            "DELETE"),
                }
            };

        }


    }
}
