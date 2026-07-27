# Cryptography & Security Skill Guide

## Key Derivation via PBKDF2-SHA256
Derive cryptographic keys from a passphrase with a salt in both Python and C#.

### Python Implementation using cryptography
```python
from cryptography.hazmat.primitives.kdf.pbkdf2 import PBKDF2HMAC
from cryptography.hazmat.primitives import hashes

def derive_key(passphrase: str, salt: bytes, iterations: int = 5000, key_length: int = 32) -> bytes:
    kdf = PBKDF2HMAC(
        algorithm=hashes.SHA256(),
        length=key_length,
        salt=salt,
        iterations=iterations
    )
    return kdf.derive(passphrase.encode('utf-8'))
```

## AES-256-CBC Decryption & Verification
Decrypting and verifying signed message payloads.

### HMAC-SHA256 Signature Verification
```python
from cryptography.hazmat.primitives import hmac
from cryptography.hazmat.primitives import hashes
import base64
import hmac as std_hmac

def verify_signature(data_str: str, signature_str: str, key: bytes) -> bool:
    data_bytes = data_str.encode('utf-8')
    sig_bytes = base64.b64decode(signature_str)
    
    h = hmac.HMAC(key, hashes.SHA256())
    h.update(data_bytes)
    try:
        h.verify(sig_bytes)
        return True
    except Exception:
        return False
```

### AES-256-CBC Block Decrypting with PKCS7 Unpadding
```python
from cryptography.hazmat.primitives.ciphers import Cipher, algorithms, modes
from cryptography.hazmat.primitives import padding

def decrypt_payload(encrypted_str: str, key: bytes) -> str:
    encrypted_bytes = base64.b64decode(encrypted_str)
    iv = encrypted_bytes[:16]
    ciphertext = encrypted_bytes[16:]
    
    cipher = Cipher(algorithms.AES(key), modes.CBC(iv))
    decryptor = cipher.decryptor()
    padded_data = decryptor.update(ciphertext) + decryptor.finalize()
    
    unpacker = padding.PKCS7(128).unpadder()
    decrypted_bytes = unpacker.update(padded_data) + unpacker.finalize()
    return decrypted_bytes.decode('utf-8')
```
