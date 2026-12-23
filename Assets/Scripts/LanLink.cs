using System;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

/// <summary>
/// Enlace LAN minimo por UDP, sin paquetes externos.
/// El jefe (Quest) hace de anfitrion en el puerto 47831.
/// El heroe (movil) busca al anfitrion con un broadcast DISCOVER
/// en la misma WiFi y despues hablan por unicast.
/// Los mensajes son texto simple separado por '|', suficiente
/// para el prototipo (1 Quest + 1 movil).
/// </summary>
public class LanLink : MonoBehaviour
{
    public const int Port = 47831;

    public bool IsHost { get; private set; }
    public bool Connected { get; private set; }
    public string Status { get; private set; } = "Sin conectar";

    /// <summary>Se llama en el hilo principal por cada mensaje recibido.</summary>
    public event Action<string> OnMessage;

    private UdpClient _udp;
    private Thread _thread;
    private volatile bool _running;
    private IPEndPoint _peer;
    private float _nextDiscover;
    private readonly ConcurrentQueue<(string msg, IPEndPoint from)> _inbox =
        new ConcurrentQueue<(string, IPEndPoint)>();

    public void StartHost()
    {
        IsHost = true;
        Open(new IPEndPoint(IPAddress.Any, Port));
        Status = "Esperando al heroe en la WiFi...";
    }

    public void StartClient()
    {
        IsHost = false;
        Open(new IPEndPoint(IPAddress.Any, 0));
        if (_udp != null) _udp.EnableBroadcast = true;
        Status = "Buscando al jefe en la WiFi...";
    }

    private void Open(IPEndPoint local)
    {
        try { _udp = new UdpClient(local); }
        catch (System.Exception e)
        {
            // Sin red no se cae la app: se juega sin conexion.
            Debug.LogError("LanLink: " + e.Message);
            Status = "Sin red: " + e.Message;
            return;
        }
        _running = true;
        _thread = new Thread(ReceiveLoop) { IsBackground = true };
        _thread.Start();
    }

    private void ReceiveLoop()
    {
        while (_running)
        {
            try
            {
                var from = new IPEndPoint(IPAddress.Any, 0);
                byte[] data = _udp.Receive(ref from);
                string msg = Encoding.UTF8.GetString(data);
                _inbox.Enqueue((msg, from));
            }
            catch (SocketException)
            {
                if (!_running) break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
        }
    }

    private void Update()
    {
        // Cliente: repetir el descubrimiento hasta conectar.
        if (!IsHost && !Connected && _udp != null && Time.time >= _nextDiscover)
        {
            _nextDiscover = Time.time + 1f;
            SendRaw("DISCOVER", new IPEndPoint(IPAddress.Broadcast, Port));
        }

        while (_inbox.TryDequeue(out var item))
        {
            if (IsHost && item.msg == "DISCOVER")
            {
                _peer = item.from;
                Connected = true;
                Status = "Heroe conectado: " + _peer.Address;
                SendRaw("WELCOME", _peer);
                continue;
            }
            if (!IsHost && item.msg == "WELCOME")
            {
                _peer = item.from;
                Connected = true;
                Status = "Conectado al jefe: " + _peer.Address;
                continue;
            }
            if (Connected && _peer != null &&
                item.from.Address.Equals(_peer.Address))
            {
                OnMessage?.Invoke(item.msg);
            }
        }
    }

    public void Send(string msg)
    {
        if (_udp == null || _peer == null) return;
        SendRaw(msg, _peer);
    }

    private void SendRaw(string msg, IPEndPoint to)
    {
        try
        {
            byte[] data = Encoding.UTF8.GetBytes(msg);
            _udp?.Send(data, data.Length, to);
        }
        catch (SocketException)
        {
            // Un paquete UDP perdido no es un error: el siguiente
            // mensaje de estado lo corrige.
        }
    }

    private void OnDestroy()
    {
        _running = false;
        _udp?.Close();
    }
}
