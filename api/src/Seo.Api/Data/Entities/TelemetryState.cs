using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Seo.Api.Data.Entities;

[Table("telemetry_state")]
public partial class TelemetryState
{
    [Key]
    [Column("id")]
    public int Id { get; set; }

    [Column("install_id")]
    public string InstallId { get; set; } = null!;

    [Column("last_heartbeat_at")]
    public DateTime? LastHeartbeatAt { get; set; }

    [Column("last_version")]
    public string? LastVersion { get; set; }

    [Column("mcp_tool_call_count")]
    public int McpToolCallCount { get; set; }

    [Column("installed_at")]
    public DateTime? InstalledAt { get; set; }
}
