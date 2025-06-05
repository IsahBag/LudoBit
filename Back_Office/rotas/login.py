from flask import Flask, request, jsonify, render_template, redirect, session, url_for, flash, Blueprint
from pymssql import IntegrityError
from db_connection import get_connection
from functools import wraps
import json
import os

login_bp = Blueprint('login', __name__)

'''@login_bp.route('/login', methods=['GET', 'POST'])
def login():
    if request.method == 'POST':
        email = request.form['email']
        senha = request.form['senha']

        conn = get_connection()
        cursor = conn.cursor()
        cursor.execute("SELECT * FROM Jogadores WHERE Email=%s AND Senha=%s", (email, senha))
        usuario = cursor.fetchone()
        conn.close()

        if usuario:
            # Verifica se é admin antes de definir sessão e exibir mensagem
            if usuario[5] == 'admin':  # Coluna Tipo_User
                session['usuario_id'] = usuario[0]
                session['tipo_user'] = usuario[5]
                flash('Login realizado com sucesso!', 'success')
                return redirect(url_for('home'))
            else:
                flash('Acesso restrito: apenas administradores podem acessar este painel.', 'danger')
                return redirect(url_for('login'))
        else:
            flash('Email ou senha inválidos.', 'danger')
            return redirect(url_for('login'))
    
    return render_template('login.html')


# Rota para logout  
@login_bp.route('/logout')
def logout():
    session.clear()
    flash("Você saiu da conta.", "info")
    return redirect(url_for('login'))

# Decorators
def admin_required(f):
    @wraps(f)
    def decorated_function(*args, **kwargs):
        if 'usuario_id' not in session:
            flash("Faça login para continuar.", "warning")
            return redirect(url_for('login'))
        if session.get('tipo_user') != 'admin':
            flash("Acesso restrito a administradores.", "danger")
            return redirect(url_for('login'))
        return f(*args, **kwargs)
    return decorated_function'''

# ----------- ROTAS PARA LOGIN NO UNITY ----------- #

# Rota para login (JSON)
@login_bp.route('/api/login', methods=['POST'])
def api_login():
    data = request.get_json()
    email = data.get('email')
    senha = data.get('senha')

    if not email or not senha:
        return jsonify({"erro": "Email e senha são obrigatórios"}), 400

    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Jogadores WHERE Email=%s AND Senha=%s", (email, senha))
    row = cursor.fetchone()
    colunas = [col[0] for col in cursor.description] if row else []
    conn.close()

    if row:
        jogador = dict(zip(colunas, row))
        return jsonify(jogador), 200
    else:
        return jsonify({"erro": "Email ou senha inválidos"}), 401
