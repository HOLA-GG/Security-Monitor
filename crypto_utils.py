import base64
import hmac
from cryptography.hazmat.primitives.kdf.pbkdf2 import PBKDF2HMAC
from cryptography.hazmat.primitives import hashes
from cryptography.hazmat.primitives import hmac as crypto_hmac
from cryptography.hazmat.primitives.ciphers import Cipher, algorithms, modes
from cryptography.hazmat.backends import default_backend

_TRAFFIC_SECRET = b"SM-Cisco-IPsec-Heartbeat-Traffic-AES256-Key"
_STATIC_SALT = b"SM-Cisco-IKEv2-SecurityProtocol-v2"
_ITERATIONS = 5000
_KEY_LENGTH = 32

def _derive_traffic_key() -> bytes:
    kdf = PBKDF2HMAC(
        algorithm=hashes.SHA256(),
        length=_KEY_LENGTH,
        salt=_STATIC_SALT,
        iterations=_ITERATIONS,
        backend=default_backend()
    )
    return kdf.derive(_TRAFFIC_SECRET)

_TRAFFIC_KEY: bytes | None = None

def _get_key() -> bytes:
    global _TRAFFIC_KEY
    if _TRAFFIC_KEY is None:
        _TRAFFIC_KEY = _derive_traffic_key()
    return _TRAFFIC_KEY

def verify_signature(data_b64: str, signature_b64: str) -> bool:
    try:
        key = _get_key()
        h = crypto_hmac.HMAC(key, hashes.SHA256(), backend=default_backend())
        h.update(data_b64.encode("utf-8"))
        expected = h.finalize()
        received = base64.b64decode(signature_b64)
        return hmac.compare_digest(expected, received)
    except Exception:
        return False

def decrypt_payload(data_b64: str) -> str:
    key = _get_key()
    raw = base64.b64decode(data_b64)
    iv = raw[:16]
    ciphertext = raw[16:]
    cipher = Cipher(algorithms.AES(key), modes.CBC(iv), backend=default_backend())
    decryptor = cipher.decryptor()
    padded = decryptor.update(ciphertext) + decryptor.finalize()
    pad_len = padded[-1]
    return padded[:-pad_len].decode("utf-8")

def verify_and_decrypt(secure_payload: dict) -> str | None:
    data_b64 = secure_payload.get("Data", "")
    signature_b64 = secure_payload.get("Signature", "")
    if not data_b64 or not signature_b64:
        return None
    if not verify_signature(data_b64, signature_b64):
        return None
    return decrypt_payload(data_b64)
