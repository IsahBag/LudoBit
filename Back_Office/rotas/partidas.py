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


# Rota para detalhar a partida
@partidas_bp.route('/detalhes_partida/<int:id_partida>')
def detalhes_partida(id_partida):
    conn = get_connection()
    cursor = conn.cursor()

    cursor.execute("""
        SELECT pj.ID_Partida, pj.ID_Jogador, pj.PosicaoFinal, pj.CorPeaoNaPartida, j.Email
        FROM PartidaJogadores pj
        JOIN Jogadores j ON pj.ID_Jogador = j.ID_Jogador
        WHERE pj.ID_Partida = ?
    """, (id_partida,))

    colunas = [column[0] for column in cursor.description]
    historico = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()

    return render_template('detalhes_partida.html', historico=historico, id_partida=id_partida)
