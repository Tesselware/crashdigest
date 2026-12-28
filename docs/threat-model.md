# Threat model 0.2.0

## Assets

- Event Log entries, WER reports and evidence snippets.
- Local incident history, user notes and profile settings.
- Markdown reports selected by the user.

## Threats and controls

| Threat | Control |
|---|---|
| Arbitrary command execution from log text | No shell or process execution APIs |
| Unauthorized system changes | Event Log and WER collectors are read-only, manifest is `asInvoker` |
| Sensitive path leakage in export | Export is explicit, privacy note warns about evidence, redaction remains planned |
| Corrupt local JSON | Load failures fall back to empty/default state |
| Large WER archive | Directory enumeration is capped at 500 reports |
| Unavailable or denied source | Per-source warning is shown and other sources continue |
| User note persistence failure | Save errors become local status text, scan data remains readable |
| Restore overwrites local state | Confirmation, automatic rollback archive and undo command |
| Accidental destructive action | No registry/service/log deletion or auto-remediation exists |

## Data boundaries

No network telemetry is sent. The app writes only its own JSON files and user-selected Markdown exports. Windows Event Log, WER files, services and registry are never modified.

## Future hardening

- Redact paths and host identifiers in export preview.
- Add signed binaries, SBOM and update integrity checks.
- Add minidump parser with a separate read-only boundary.

