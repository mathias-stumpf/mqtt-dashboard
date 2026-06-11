using MQTTnet;
using MQTTnet.Client;
using System.Text;
using System.Collections.Concurrent;

namespace espnodered.Services
{
    public class MqttService
    {
        private IMqttClient? _mqttClient;

        // Gerenciamento de navegadores movido para cá (Singleton seguro)
        private readonly ConcurrentBag<StreamWriter> _clientesConectados = new();

        public async Task IniciarAsync()
        {
            var factory = new MqttFactory();
            _mqttClient = factory.CreateMqttClient();

            var options = new MqttClientOptionsBuilder()
                .WithTcpServer("broker.hivemq.com", 1883)
                .Build();

            _mqttClient.ApplicationMessageReceivedAsync += async e =>
            {
                var topico = e.ApplicationMessage.Topic;
                var payload = e.ApplicationMessage.PayloadSegment;
                string mensagem = payload.Count > 0 ? Encoding.UTF8.GetString(payload) : string.Empty;

                if (topico == "desligarm2/zacmathias")
                {
                    Console.WriteLine($"[LEITOR] Chegou em {topico} -> {mensagem}");
                    
                    // Dispara diretamente para os navegadores de forma segura
                    EnviarParaNavegadores(mensagem);
                }
                else 
                {
                    Console.WriteLine($"[MQTT Recebido] Tópico: {topico} | Mensagem: {mensagem}");
                }

                await Task.CompletedTask;
            };

            await _mqttClient.ConnectAsync(options);
            await _mqttClient.SubscribeAsync("zacmathias");
            await _mqttClient.SubscribeAsync("desligarm2/zacmathias");

            Console.WriteLine("Conectado com sucesso ao broker HiveMQ!");
        }

        public async Task PublicarAsync(string valor)
        {
            if (_mqttClient == null || !_mqttClient.IsConnected) return;

            var mensagem = new MqttApplicationMessageBuilder()
                .WithTopic("zacmathias")
                .WithPayload(valor)
                .Build();

            await _mqttClient.PublishAsync(mensagem);
        }

        // Adiciona um navegador web à transmissão contínua
        public void AdicionarCliente(StreamWriter writer)
        {
            _clientesConectados.Add(writer);
        }

        // Transmite em tempo real para as telas ativas
        private void EnviarParaNavegadores(string mensagem)
        {
            var clientesValidos = new ConcurrentBag<StreamWriter>();

            foreach (var cliente in _clientesConectados.ToArray())
            {
                try
                {
                    // Formato padrão obrigatório do SSE
                    cliente.WriteAsync($"data: {mensagem}\n\n").Wait();
                    cliente.FlushAsync().Wait();
                    
                    clientesValidos.Add(cliente);
                }
                catch
                {
                    Console.WriteLine("[Stream] Um cliente desconectou e foi removido.");
                }
            }

            // Limpa referências mortas substituindo a lista antiga de forma limpa
            // Como ConcurrentBag não possui Clear() direto por design concorrente, esvaziamos recriando:
            while (_clientesConectados.TryTake(out _));
            foreach (var c in clientesValidos) _clientesConectados.Add(c);
        }
    }
}