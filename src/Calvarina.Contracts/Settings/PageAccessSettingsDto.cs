namespace Calvarina.Contracts.Settings;

/// <summary>Da quali pagine web si apre automaticamente la pagina "game" quando inizia la partita.</summary>
public class PageAccessSettingsDto
{
    public bool OpenFromLobby { get; set; } = true;
    public bool OpenFromDashboard { get; set; } = true;
}
