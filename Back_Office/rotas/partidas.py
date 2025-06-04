from flask import Flask, request, jsonify, render_template, redirect, session, url_for, flash, Blueprint
from pymssql import IntegrityError
from db_connection import get_connection
import json
import os

partidas_bp = Blueprint('partidas', __name__)

# Rota para listar partidas
@partidas_bp.route('/listar_partidas')
#@admin_required
def listar_partidas():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Partida")
    colunas = [column[0] for column in cursor.description]
    partidas = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_partidas.html', partidas=partidas)


# Rota para detalhes da partida
@partidas_bp.route('/detalhes_partida')
#@admin_required
def detalhes_partida():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM PartidaJogadores")
    colunas = [column[0] for column in cursor.description]
    historico = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('detalhes_partida.html', historico=historico)
