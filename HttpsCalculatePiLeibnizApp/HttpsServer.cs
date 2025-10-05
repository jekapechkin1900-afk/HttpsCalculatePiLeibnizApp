using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Web;
using HttpsCalculatePiLeibnizApp;

public class HttpsServer
{
	private readonly TcpListener _listener;
	private readonly X509Certificate2 _serverCertificate;

	public HttpsServer(string ipAddress, int port, string certificatePath, string certificatePassword)
	{
		_serverCertificate = new X509Certificate2(certificatePath, certificatePassword);
		IPAddress localAddr = IPAddress.Parse(ipAddress);
		_listener = new TcpListener(localAddr, port);
	}

	public void Start()
	{
		_listener.Start();
		Console.WriteLine($"Сервер запущен и слушает на https://localhost:{((IPEndPoint)_listener.LocalEndpoint).Port}/");
		Console.WriteLine("Ожидание подключений...");

		while (true)
		{
			TcpClient client = _listener.AcceptTcpClient();
			ThreadPool.QueueUserWorkItem(HandleClient, client);
		}
	}

	private void HandleClient(object clientObj)
	{
		TcpClient client = (TcpClient)clientObj;
		using SslStream sslStream = new(client.GetStream(), false);
		try
		{
			sslStream.AuthenticateAsServer(_serverCertificate, clientCertificateRequired: false, enabledSslProtocols: SslProtocols.Tls12, checkCertificateRevocation: false);
			Console.WriteLine("Клиент подключен по HTTPS.");

			using var reader = new StreamReader(sslStream, Encoding.UTF8, true, 1024, true);
			string requestLine = reader.ReadLine();
			if (string.IsNullOrEmpty(requestLine)) return;

			var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
			string headerLine;
			while (!string.IsNullOrEmpty(headerLine = reader.ReadLine()))
			{
				var parts = headerLine.Split([':'], 2);
				if (parts.Length == 2) headers[parts[0].Trim()] = parts[1].Trim();
			}

			Console.WriteLine("\n--- Получен запрос ---");
			Console.WriteLine(requestLine);

			string[] requestLineParts = requestLine.Split(' ');
			string method = requestLineParts[0];
			string path = requestLineParts[1];

			if (method == "POST")
			{
				if (headers.TryGetValue("Content-Length", out var contentLengthStr) &&
					int.TryParse(contentLengthStr, out int contentLength) &&
					contentLength > 0)
				{
					char[] buffer = new char[contentLength];
					reader.Read(buffer, 0, contentLength);
					string body = new(buffer);
					HandlePostRequest(sslStream, body);
				}
			}
			else if (method == "GET" && path == "/")
			{
				HandleGetRequest(sslStream);
			}
			else
			{
				SendNotFoundResponse(sslStream);
			}
		}
		catch (Exception e)
		{
			Console.WriteLine($"Произошла ошибка: {e.Message}");
		}
		finally
		{
			sslStream.Close();
			client.Close();
			Console.WriteLine("Соединение с клиентом закрыто.");
		}
	}

	private void HandleGetRequest(SslStream sslStream)
	{
		string htmlContent = @"
			<!DOCTYPE html>
			<html lang='ru'>
			<head>
				<meta charset='UTF-8'>
				<title>Вычисление числа Пи</title>
				<style>
					body { font-family: Arial, sans-serif; background-color: #f4f4f9; color: #333; margin: 2em; }
					.container { max-width: 600px; margin: auto; background: white; padding: 2em; border-radius: 8px; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }
					h1 { color: #444; }
					input[type='number'] { width: 100%; padding: 10px; margin-bottom: 1em; border: 1px solid #ccc; border-radius: 4px; }
					input[type='submit'] { background-color: #28a745; color: white; padding: 10px 15px; border: none; border-radius: 4px; cursor: pointer; }
					input[type='submit']:hover { background-color: #218838; }
				</style>
			</head>
			<body>
				<div class='container'>
					<h1>Вычисление числа Пи (формула Лейбница)</h1>
					<p>Этот метод позволяет вычислить большое количество знаков за разумное время.</p>
					<form action='/' method='post'>
						<label for='digits'>Введите количество знаков после запятой (до 50):</label><br>
						<input type='number' id='digits' name='digits' value='50' min='1' max='50' required><br>
						<input type='submit' value='Вычислить'>
					</form>
				</div>
			</body>
			</html>";

		SendHttpResponse(sslStream, "200 OK", "text/html; charset=utf-8", htmlContent);
	}

	private void HandlePostRequest(SslStream sslStream, string requestBody)
	{
		var formData = HttpUtility.ParseQueryString(requestBody);
		string digitsStr = formData["digits"];
		string resultPi = "Ошибка: не удалось получить данные.";
		string requestedDigits = "N/A";

		try
		{
			int digits = int.Parse(digitsStr);
			requestedDigits = digits.ToString();

			if (digits > 50 || digits < 1)
			{
				resultPi = "Ошибка: Количество знаков должно быть в диапазоне от 1 до 50.";
			}
			else
			{
				resultPi = PiLeibnizCalculator.CalculatePiLeibniz(digits);
			}

		}
		catch (FormatException)
		{
			resultPi = "Ошибка: Введено некорректное значение. Пожалуйста, введите целое число.";
		}

		string htmlContent = $@"
			<!DOCTYPE html>
			<html lang='ru'>
			<head>
				<meta charset='UTF-8'>
				<title>Результат вычисления Пи</title>
				<style>
					body {{ font-family: Arial, sans-serif; background-color: #f4f4f9; color: #333; margin: 2em; }}
					.container {{ max-width: 800px; margin: auto; background: white; padding: 2em; border-radius: 8px; box-shadow: 0 2px 10px rgba(0,0,0,0.1); }}
					h1 {{ color: #444; }}
					p {{ font-size: 1.1em; }}
					.result {{ background-color: #e9ecef; padding: 1em; border-radius: 4px; word-wrap: break-word; font-family: 'Courier New', monospace; font-size: 1.2em; }}
					a {{ color: #007bff; text-decoration: none; }}
					a:hover {{ text-decoration: underline; }}
				</style>
			</head>
			<body>
				<div class='container'>
					<h1>Результат вычисления (формула Лейбница)</h1>
					<p><strong>Запрошенное количество знаков:</strong> {requestedDigits}</p>
					<p><strong>Результат:</strong></p>
					<p class='result'>{resultPi}</p>
					<br>
					<a href='/'>Попробовать еще раз</a>
				</div>
			</body>
			</html>";

		SendHttpResponse(sslStream, "200 OK", "text/html; charset=utf-8", htmlContent);
	}

	private void SendHttpResponse(SslStream stream, string statusCode, string contentType, string content)
	{
		byte[] contentBytes = Encoding.UTF8.GetBytes(content);
		var responseBuilder = new StringBuilder();
		responseBuilder.AppendLine($"HTTP/1.1 {statusCode}");
		responseBuilder.AppendLine($"Content-Type: {contentType}");
		responseBuilder.AppendLine($"Content-Length: {contentBytes.Length}");
		responseBuilder.AppendLine("Connection: close");
		responseBuilder.AppendLine();
		byte[] headerBytes = Encoding.UTF8.GetBytes(responseBuilder.ToString());
		stream.Write(headerBytes, 0, headerBytes.Length);
		stream.Write(contentBytes, 0, contentBytes.Length);
		stream.Flush();
	}

	private void SendNotFoundResponse(SslStream sslStream)
	{
		string content = "<h1>404 Not Found</h1><p>The requested resource was not found.</p>";
		SendHttpResponse(sslStream, "404 Not Found", "text/html; charset=utf-8", content);
	}
}