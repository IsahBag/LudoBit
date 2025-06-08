from flask import Flask, request, jsonify, render_template, redirect, session, url_for, flash, Blueprint
from pymssql import IntegrityError
from db_connection import get_connection
import json
import os

compras_bp = Blueprint('compras', __name__)


# Rota para listar compras
@compras_bp.route('/listar_compras')
#@admin_required
def listar_compras():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Compra")
    colunas = [column[0] for column in cursor.description]
    compras = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_compras.html', compras=compras)


# Rota para criar nova compra
@compras_bp.route('/nova_compra', methods=['GET', 'POST'])
#@admin_required
def nova_compra():
    conn = get_connection()
    cursor = conn.cursor()

    # Buscar pacotes para preencher o dropdown
    cursor.execute("SELECT ID_Pacote, Nome FROM Pacote")
    pacotes = cursor.fetchall()

    # Buscar jogadores para preencher o dropdown
    cursor.execute("SELECT ID_Jogador, NomeUsuario FROM Jogadores")
    jogadores = cursor.fetchall()

    if request.method == 'POST':
        dados = request.form

        # Se nenhum ID de skin ou jogadir for selecionado, usa a primeira da lista
        id_pacote = dados.get('Id_Pacote') or (str(pacotes[0][0]) if pacotes else None)
        id_jogador = dados.get('Id_Jogador') or (str(jogadores[0][0]) if jogadores else None)

        cursor.execute("""
            INSERT INTO Compra (ID_Jogador, ID_Pacote)
            VALUES (%s, %s)
        """, (
            id_jogador,
            id_pacote
        ))
        conn.commit()
        cursor.execute("SELECT * FROM Compra")
        colunas = [column[0] for column in cursor.description]
        compras = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()
        return render_template('listar_compras.html', compras=compras, mensagem="Compra registrada com sucesso!", tipo="success")
    return render_template('nova_compra.html', pacotes=pacotes, jogadores=jogadores)


# Rota para editar compra
@compras_bp.route('/editar_compra/<int:id>', methods=['GET', 'POST'])
#@admin_required
def editar_compra(id):
    conn = get_connection()
    cursor = conn.cursor()
    if request.method == 'POST':
        dados = request.form
        cursor.execute("""
            UPDATE Compra SET ID_Jogador = %s, ID_Pacotes = %s
            WHERE ID_Compra = %s
        """, (
            dados['ID_Jogador'],
            dados['ID_Pacotes'],
            id
        ))
        conn.commit()
        cursor.execute("SELECT * FROM Compra")
        colunas = [column[0] for column in cursor.description]
        compras = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()
        return render_template('listar_compras.html', compras=compras, mensagem="Compra atualizada com sucesso!", tipo="success")
    else:
        # Buscar dados da compra
        cursor.execute("SELECT * FROM Compra WHERE ID_Compra = %s", (id,))
        colunas = [column[0] for column in cursor.description]
        compra = dict(zip(colunas, cursor.fetchone()))

        # Buscar os temas disponíveis
        cursor.execute("SELECT ID_Pacote, Nome FROM Pacote")
        pacotes = cursor.fetchall()

        # Buscar os jogadores disponíveis
        cursor.execute("SELECT ID_Jogador, NomeUsuario FROM Jogadores")
        jogadores = cursor.fetchall()

        conn.close()
        return render_template('editar_compra.html', compra=compra, jogadores=jogadores, pacotes=pacotes)

# Rota para excluir compra
@compras_bp.route('/deletar_compra/<int:id>', methods=['POST'])
#@admin_required
def deletar_compra(id):
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("DELETE FROM Compra WHERE ID_Compra = %s", (id,))
    conn.commit()
    cursor.execute("SELECT * FROM Compra")
    colunas = [column[0] for column in cursor.description]
    compras = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_compras.html', compras=compras, mensagem="Compra excluída com sucesso!", tipo="success")

# Confirmação da exclusão da compra
@compras_bp.route('/confirmar_delete_compra/<int:id>')
#@admin_required
def confirmar_delete_compra(id):
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Compra WHERE ID_COmpra = %s", (id,))
    row = cursor.fetchone()
    if row is None:
        conn.close()
        return "Compra não encontrada", 404
    colunas = [column[0] for column in cursor.description]
    compra = dict(zip(colunas, row))
    conn.close()
    return render_template('confirmar_delete_compra.html', compra=compra)

# ----------- ROTAS PARA O UNITY ----------- #

