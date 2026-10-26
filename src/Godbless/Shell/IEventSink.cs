namespace Godbless.Shell;

// Cekirdekten arayuze olay gonderir; arayuz ui.ready demeden gonderilenler atilir.
public interface IEventSink
{
    void Send<T>(string type, T data);
}
