using Microsoft.AspNetCore.Mvc;
using SinergyIT_Staj.ShopAPI.CRUD;

namespace SinergyIT_Staj.ShopAPI
{
    [ApiController]
    [Route("api/products")]
    public class ShopController : ControllerBase
    {
        private ShopCreateProduct _createHandler;
        private ShopReadProduct _getHandler;
        private ShopUpdateProduct _updateHandler;
        private ShopRemoveProduct _deleteHandler;

        public ShopController(
            ShopCreateProduct createHandler,
            ShopReadProduct getHandler,
            ShopUpdateProduct updateHandler,
            ShopRemoveProduct deleteHandler)
        {
            _createHandler = createHandler;
            _getHandler = getHandler;
            _updateHandler = updateHandler;
            _deleteHandler = deleteHandler;
        }

        [HttpPost]
        public async Task<IActionResult> Create(ProductDto dto)
        {
            var result = await _createHandler.Handle(dto);
            return Ok(result);
        }

        [HttpGet("{id}")]
        public async Task<IActionResult> Get(int id)
        {
            var result = await _getHandler.Handle(id);
            if (result == null) return NotFound();
            return Ok(result);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> Update(int id, ProductDto dto)
        {
            var success = await _updateHandler.Handle(id, dto);
            if (!success) return NotFound();
            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var success = await _deleteHandler.Handle(id);
            if (!success) return NotFound();
            return NoContent();
        }
    }
}
