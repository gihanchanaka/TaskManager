using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using TaskManagerAPI.Data;
using TaskManagerAPI.Models;

namespace TaskManagerAPI.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class TasksController : ControllerBase
    {
        private readonly TaskDbContext _context;

        public TasksController(TaskDbContext context)
        {
            _context = context;
        }

        [HttpGet]
        [Authorize]
        public IActionResult GetAll(
            [FromQuery] string? search = null,
            [FromQuery] string sort = "createdAt",
            [FromQuery] string dir = "desc",
            [FromQuery] string status = "all")
        {
            IQueryable<TaskItem> query = _context.Tasks;

            // 🔍 Search
            if (!string.IsNullOrWhiteSpace(search))
            {
                var lower = search.ToLower();
                query = query.Where(t =>
                    t.Title.ToLower().Contains(lower) ||
                    (t.Description != null && t.Description.ToLower().Contains(lower)));
            }

            // ✅ Status filter
            if (status == "open")
                query = query.Where(t => !t.IsCompleted);
            else if (status == "done")
                query = query.Where(t => t.IsCompleted);

            // ↕ Sorting
            query = sort.ToLower() switch
            {
                "title" => dir == "asc"
                    ? query.OrderBy(t => t.Title)
                    : query.OrderByDescending(t => t.Title),
                "createdat" => dir == "asc"
                    ? query.OrderBy(t => t.CreatedAt)
                    : query.OrderByDescending(t => t.CreatedAt),
                _ => query.OrderByDescending(t => t.CreatedAt)
            };

            return Ok(query.ToList());
        }



        [HttpGet("{id}")]
        [Authorize]
        public IActionResult Get(int id)
        {
            var task = _context.Tasks.Find(id);
            return task == null ? NotFound() : Ok(task);
        }

        [HttpPost]
        [Authorize]
        public IActionResult Create([FromBody] TaskItem task)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            task.CreatedAt = DateTime.Now;
            task.UpdatedAt = DateTime.Now;

            _context.Tasks.Add(task);
            _context.SaveChanges();

            return CreatedAtAction(nameof(Get), new { id = task.Id }, task);
        }

        [HttpPut("{id}")]
        [Authorize]
        public IActionResult Update(int id, [FromBody] TaskItem updated)
        {
            var task = _context.Tasks.Find(id);
            if (task == null) return NotFound();

            task.Title = updated.Title;
            task.Description = updated.Description;
            task.IsCompleted = updated.IsCompleted;
            task.UpdatedAt = DateTime.Now;

            _context.SaveChanges();
            return Ok(task);
        }

        [HttpDelete("{id}")]
        [Authorize]
        public IActionResult Delete(int id)
        {
            var task = _context.Tasks.Find(id);
            if (task == null) return NotFound();

            _context.Tasks.Remove(task);
            _context.SaveChanges();
            return NoContent();
        }

        [HttpPatch("{id}/toggle")]
        [Authorize]
        public IActionResult Toggle(int id)
        {
            var task = _context.Tasks.Find(id);
            if (task == null) return NotFound();

            task.IsCompleted = !task.IsCompleted; // flip the flag
            task.UpdatedAt = DateTime.Now;

            _context.SaveChanges();
            return Ok(task);
        }

    }
}
