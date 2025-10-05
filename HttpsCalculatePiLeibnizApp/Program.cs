string certificatePath = "server.pfx";
string certificatePassword = "password";

if (!File.Exists(certificatePath))
{
	Console.WriteLine($"Ошибка: Сертификат не найден по пути '{certificatePath}'.");
	return;
}

var server = new HttpsServer("127.0.0.1", 8443, certificatePath, certificatePassword);
server.Start();