using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Cinema;
using Cinema.Shared;

namespace Cinema.Api.Controllers
{
    [ApiController]
    [Route("api/movies")]
    public class MoviesController : ControllerBase
    {
        // GET api/movies/catalog — каталог
        [HttpGet("catalog")]
        public async Task<ActionResult<List<MovieCatalogItem>>> GetCatalog()
            => Ok(await MovieRepository.GetCatalogMoviesAsync());

        // GET api/movies/films?search=... — список для FilmsEditForm
        [HttpGet("films")]
        public async Task<ActionResult<List<FilmEditItem>>> GetFilms([FromQuery] string search = null)
            => Ok(await FilmEditRepository.GetFilmsAsync(search));

        // GET api/movies/5 — детали
        [HttpGet("{id:int}")]
        public async Task<ActionResult<MovieDetailsDto>> GetDetails(int id)
        {
            var movie = await MovieRepository.GetMovieDetailsAsync(id);
            return movie == null ? NotFound() : Ok(movie);
        }

        // GET api/movies/for-selection
        [HttpGet("for-selection")]
        public async Task<ActionResult<List<MovieSelectionItem>>> GetForSelection()
            => Ok(await MovieEditService.GetMoviesForSelectionAsync());

        // GET api/movies/edit/5
        [HttpGet("edit/{id:int}")]
        public async Task<ActionResult<MovieEditModel>> GetForEdit(int id)
        {
            var m = await MovieEditService.GetMovieForEditAsync(id);
            return m == null ? NotFound() : Ok(m);
        }

        // PUT api/movies/edit
        [HttpPut("edit")]
        public async Task<IActionResult> SaveEdit([FromBody] MovieEditModel model)
        {
            await MovieEditService.SaveMovieAsync(model);
            return NoContent();
        }

        // DELETE api/movies/5
        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            await FilmEditRepository.DeleteFilmAsync(id);
            return NoContent();
        }
    }
}