# Flask & SQLAlchemy Skill Guide

## Flask Structure & Context Management
Best practices for Flask routing, response parsing, and robust error handling.

### App Setup with DB Config
```python
from flask import Flask, jsonify, request
from flask_sqlalchemy import SQLAlchemy
import os

app = Flask(__name__)
app.config['SQLALCHEMY_DATABASE_URI'] = os.environ.get('DATABASE_URL', 'sqlite:///database.db')
app.config['SQLALCHEMY_TRACK_MODIFICATIONS'] = False
db = SQLAlchemy(app)
```

### Route Request Validation & JSON Response
```python
@app.route('/api/heartbeat', methods=['POST'])
def process_heartbeat():
    payload = request.get_json(silent=True)
    if not payload:
        return jsonify({"error": "Invalid request body"}), 400
    
    try:
        return jsonify({"status": "processed"}), 200
    except Exception as ex:
        return jsonify({"error": "Internal server error"}), 500
```

## SQLAlchemy Database Modeling & Queries
Declaring models, setting up foreign keys, and executing operations securely.

### Model Declaration with Automatic Columns
```python
class Soldier(db.Model):
    __tablename__ = 'soldiers'
    
    id = db.Column(db.Integer, primary_key=True)
    hwid = db.Column(db.String(100), unique=True, nullable=False)
    name = db.Column(db.String(100), nullable=False)
    last_seen = db.Column(db.DateTime, nullable=False)
```

### Atomic Database Transaction
```python
def save_or_update_soldier(hwid, name, timestamp):
    soldier = Soldier.query.filter_by(hwid=hwid).first()
    if not soldier:
        soldier = Soldier(hwid=hwid, name=name, last_seen=timestamp)
        db.session.add(soldier)
    else:
        soldier.name = name
        soldier.last_seen = timestamp
    
    try:
        db.session.commit()
    except Exception:
        db.session.rollback()
        raise
```
