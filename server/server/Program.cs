using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;

namespace server
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            int port = 4000;
            TcpListener server = new TcpListener(IPAddress.Any, port);
            server.Start();
            Console.WriteLine($"Server Listening on port {port}...");

            while (true)
            {
                TcpClient client = await server.AcceptTcpClientAsync();
                Console.WriteLine($"Client connected from: {client.Client.RemoteEndPoint}");

                _ = Task.Run(async () =>
                {
                    try
                    {
                        await HandleClientAsync(client);
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"Error handling client: {ex.Message}");
                    }
                    finally
                    {
                        client.Close();
                        Console.WriteLine("Client connection closed safely.");
                    }
                });
            }
        }

        private static async Task HandleClientAsync(TcpClient client)
        {
            using (NetworkStream ns = client.GetStream())
            {
                while (client.Connected)
                {
                    byte[] lengthBuffer = new byte[8];
                    int bytesRead = await ReadExactAsync(ns, lengthBuffer, 8);

                    if (bytesRead == 0) break;

                    long fileLength = BitConverter.ToInt64(lengthBuffer, 0);

                    byte[] fileBuffer = new byte[fileLength];
                    await ReadExactAsync(ns, fileBuffer, (int)fileLength);

                    byte[] compressedData;
                    using (MemoryStream outputStream = new MemoryStream())
                    {
                        using (GZipStream gzipStream = new GZipStream(outputStream, CompressionMode.Compress))
                        {
                            await gzipStream.WriteAsync(fileBuffer, 0, fileBuffer.Length);
                        }
                        compressedData = outputStream.ToArray();
                    }

                    long compressedLength = compressedData.Length;
                    byte[] responseLengthBuffer = BitConverter.GetBytes(compressedLength);
                    await ns.WriteAsync(responseLengthBuffer, 0, responseLengthBuffer.Length);

                    await ns.WriteAsync(compressedData, 0, compressedData.Length);
                    await ns.FlushAsync();
                    Console.WriteLine("Compressed response transmitted back to client.\n");
                }
            }
        }

        private static async Task<int> ReadExactAsync(NetworkStream stream, byte[] buffer, int totalBytesToRead)
        {
            int bytesReadTotal = 0;
            while (bytesReadTotal < totalBytesToRead)
            {
                int read = await stream.ReadAsync(buffer, bytesReadTotal, totalBytesToRead - bytesReadTotal);
                if (read == 0)
                {
                    return 0;
                }
                bytesReadTotal += read;
            }
            return bytesReadTotal;
        }
    }
}
