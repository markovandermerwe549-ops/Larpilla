#!/usr/bin/env bash
# Makes the key pair behind player passes (bans, trophies and staff rights).
#   public half  -> Assets/Larpilla/Resources/ServerKey.txt   ships with the game
#   private half -> server_key_private.txt                    goes into Unity Secret Manager as LARP_PASS_KEY; then delete the file
set -euo pipefail
cd "$(dirname "$0")/.."
command -v openssl >/dev/null || { echo "openssl is needed. On Windows, run this in Git Bash, which includes it." >&2; exit 1; }
public=Assets/Larpilla/Resources/ServerKey.txt private=server_key_private.txt
if [ -e "$public" ] && [ "${1:-}" != "--replace" ]; then echo "$public already exists. A new key makes every pass invalid; run with --replace if you mean it." >&2; exit 1; fi
umask 077
key=$(openssl genrsa 2048 2>/dev/null)
hex=$(openssl rsa -noout -modulus <<<"$key" 2>/dev/null); hex=${hex#Modulus=}
[ "${#hex}" = 512 ] || { echo "openssl gave an unexpected answer. Nothing was written." >&2; exit 1; }
{ printf "$(sed 's/../\\x&/g' <<<"$hex")" | openssl base64 -A; printf '\nAQAB\n'; } > "$public"; chmod 644 "$public"
tr '\n' ' ' <<<"$key" > "$private"   # on one line, so it survives being pasted into a form
echo "Public key:  $public (commit it)"
echo "Private key: $private (paste into Unity Cloud > Secret Manager as LARP_PASS_KEY, then delete the file)"
