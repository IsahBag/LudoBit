from flask import Flask, request, jsonify, render_template, redirect, session, url_for, flash, Blueprint
from datetime import datetime
from pymssql import IntegrityError
from functools import wraps
from rotas import blueprints
import pymssql
import json
import os
import requests
import base64
# from dotenv import load_dotenv

app = Flask(__name__)

# ----------- CONFIGURAÇÕES ----------- #
#app.secret_key = 'chave_super_secreta_segura'

IMGUR_CLIENT_ID = os.environ.get("IMGUR_CLIENT_ID")

# Upload das imagens
def upload_para_imgur(imagem):
    if imagem:
        conteudo = imagem.read()
        imagem_base64 = base64.b64encode(conteudo).decode('utf-8')
        headers = {"Authorization": f"Client-ID {IMGUR_CLIENT_ID}"}
        data = {'image': imagem_base64}
        response = requests.post("https://api.imgur.com/3/image", headers=headers, data=data)
        if response.status_code == 200:
            return response.json()['data']['link']
        else:
            print("Erro ao fazer upload no Imgur:", response.status_code, response.text)
    return None

# Filtro para formato de data
@app.template_filter('format_datetime')
def format_datetime(value):
    if value is None:
        return '--'
    if isinstance(value, datetime):
        return value.strftime('%d/%m/%y %H:%M')
    return value


blueprints(app)

if __name__ == '__main__':
    app.run(debug=True)