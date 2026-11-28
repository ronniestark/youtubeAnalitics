namespace YouTubeStats.Api.Services.YouTube;

/// <summary>
/// Hace falta (otra vez) el permiso OAuth de tu cuenta de YouTube.
/// ErrorHandler la convierte en 401 y el front muestra el botón "Conectar con YouTube".
/// </summary>
public class YouTubeAuthRequiredException(string message) : Exception(message);