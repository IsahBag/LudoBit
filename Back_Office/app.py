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