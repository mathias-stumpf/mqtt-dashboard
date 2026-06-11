using Microsoft.AspNetCore.Mvc;
using espnodered.Services;

namespace espnodered.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class MqttController : ControllerBase
    {
        private readonly MqttService _mqttService;

        public MqttController(MqttService mqttService)
        {
            _mqttService = mqttService;
        }

        [HttpPost("Enviar")]
        public async Task<IActionResult> Enviar([FromBody] string valor)
        {
            await _mqttService.PublicarAsync(valor);
            return Ok(new { status = "Sucesso", mensagem = $"Valor enviado: {valor}" });
        }

        [HttpGet("Stream")]
        public async Task ObterStream()
        {
            Response.Headers.Append("Content-Type", "text/event-stream");
            Response.Headers.Append("Cache-Control", "no-cache");
            Response.Headers.Append("Connection", "keep-alive");

            await Response.Body.FlushAsync();

            var writer = new StreamWriter(Response.Body);
            
            // Registra o fluxo no serviço unificado
            _mqttService.AdicionarCliente(writer);

            try
            {
                while (!Request.HttpContext.RequestAborted.IsCancellationRequested)
                {
                    await Task.Delay(1000); 
                }
            }
            catch (TaskCanceledException)
            {
                // Conexão encerrada pelo navegador voluntariamente
            }
        }
    }
}