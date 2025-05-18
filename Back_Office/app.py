from flask import Flask, request, jsonify, render_template, redirect
from dotenv import load_dotenv
from datetime import datetime
import pymssql
import os

app = Flask(__name__)

load_dotenv()

# Filtro para formato de data
@app.template_filter('format_datetime')
def format_datetime(value):
    if value is None:
        return '--'
    if isinstance(value, datetime):
        return value.strftime('%d/%m/%y %H:%M')
    return value

# Conexão com SQL
def get_connection():
    return pymssql.connect(
        server=os.getenv("DB_SERVER"),
        user=os.getenv("DB_USERNAME"),
        password=os.getenv("DB_PASSWORD"),
        database=os.getenv("DB_NAME"),
        port=1433
    )

# Rota para listar itens
@app.route('/itens', methods=['GET'])
def listar_itens():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Itens")
    colunas = [column[0] for column in cursor.description]
    resultado = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return jsonify(resultado)

# Rota para criar item
@app.route('/itens', methods=['POST'])
def criar_item():
    dados = request.json
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("""
        INSERT INTO Itens (Nome, Descricao, Imagem, EhGratis, ValorMoedas, Num_Vitorias)
        VALUES (%s, %s, %s, %s, %s, %s)
    """, (
        dados['Nome'],
        dados['Descricao'],
        dados.get('Imagem'),
        dados.get('EhGratis', 0),
        dados.get('ValorMoedas', 0),
        dados.get('Num_Vitorias', 0)
    ))
    conn.commit()
    conn.close()
    return jsonify({'mensagem': 'Item criado com sucesso'}), 201

# Rota para atualizar item
@app.route('/itens/<int:id>', methods=['PUT'])
def atualizar_item(id):
    dados = request.json
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("""
        UPDATE Itens SET 
            Nome = %s, 
            Descricao = %s, 
            Imagem = %s, 
            EhGratis = %s, 
            ValorMoedas = %s, 
            Num_Vitorias = %s
        WHERE ID_Item = %s
    """, (
        dados['Nome'],
        dados['Descricao'],
        dados.get('Imagem'),
        dados.get('EhGratis', 0),
        dados.get('ValorMoedas', 0),
        dados.get('Num_Vitorias', 0),
        id
    ))
    conn.commit()
    conn.close()
    return jsonify({'mensagem': 'Item atualizado com sucesso'})

# Rota para deletar item
@app.route('/deletar_item/<int:id>', methods=['POST'])
def deletar_item(id):
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("DELETE FROM Itens WHERE ID_Item = %s", (id,))
    conn.commit()
    conn.close()
    return redirect('/listar_itens')

@app.route('/')
def home():
    return render_template('index.html')

@app.route('/listar_itens')
def listar_itens_html():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Itens")
    colunas = [column[0] for column in cursor.description]
    resultado = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_itens.html', itens=resultado)

@app.route('/novo_item', methods=['GET', 'POST'])
def novo_item():
    if request.method == 'POST':
        dados = request.form
        conn = get_connection()
        cursor = conn.cursor()
        cursor.execute("""
            INSERT INTO Itens (Nome, Descricao, Imagem, EhGratis, ValorMoedas, Num_Vitorias)
            VALUES (%s, %s, %s, %s, %s, %s)
        """, (
            dados['Nome'],
            dados['Descricao'],
            dados.get('Imagem'),
            int(dados.get('EhGratis', 0)),
            int(dados.get('ValorMoedas', 0)),
            int(dados.get('Num_Vitorias', 0))
        ))
        conn.commit()
        conn.close()
        return redirect('/listar_itens')
    return render_template('novo_item.html')

@app.route('/editar_item/<int:id>', methods=['GET', 'POST'])
def editar_item(id):
    conn = get_connection()
    cursor = conn.cursor()
    if request.method == 'POST':
        dados = request.form
        cursor.execute("""
            UPDATE Itens SET 
                Nome = %s, Descricao = %s, Imagem = %s, 
                EhGratis = %s, ValorMoedas = %s, Num_Vitorias = %s
            WHERE ID_Item = %s
        """, (
            dados['Nome'],
            dados['Descricao'],
            dados.get('Imagem'),
            int(dados.get('EhGratis', 0)),
            int(dados.get('ValorMoedas', 0)),
            int(dados.get('Num_Vitorias', 0)),
            id
        ))
        conn.commit()
        conn.close()
        return redirect('/listar_itens')
    else:
        cursor.execute("SELECT * FROM Itens WHERE ID_Item = %s", (id,))
        colunas = [column[0] for column in cursor.description]
        item = dict(zip(colunas, cursor.fetchone()))
        conn.close()
        return render_template('editar_item.html', item=item)

@app.route('/confirmar_delete_item/<int:id>')
def confirmar_delete_item(id):
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Itens WHERE ID_Item = %s", (id,))
    row = cursor.fetchone()
    if row is None:
        conn.close()
        return "Item não encontrado", 404
    colunas = [column[0] for column in cursor.description]
    item = dict(zip(colunas, row))
    conn.close()
    return render_template('confirmar_delete_item.html', item=item)

# ----------- ROTAS DE JOGADORES ----------- #

@app.route('/listar_jogadores')
def listar_jogadores():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Jogadores")
    colunas = [column[0] for column in cursor.description]
    jogadores = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_jogadores.html', jogadores=jogadores)

@app.route('/novo_jogador', methods=['GET', 'POST'])
def novo_jogador():
    if request.method == 'POST':
        dados = request.form
        conn = get_connection()
        cursor = conn.cursor()
        cursor.execute("""
            INSERT INTO Jogadores (NomeUsuario, Email, Senha, Id_Skin, Tipo_User, ImagemUsuario, Moedas, Gemas, Partidas, Vitorias)
            VALUES (%s, %s, %s, %s, %s, %s, %s, %s, %s, %s)
        """, (
            dados['NomeUsuario'],
            dados['Email'],
            dados['Senha'],
            dados.get('Id_Skin'),
            dados.get('Tipo_User'),
            dados.get('ImagemUsuario'),
            dados.get('Moedas', 0),
            dados.get('Gemas', 0),
            dados.get('Partidas', 0),
            dados.get('Vitorias', 0)
        ))
        conn.commit()
        conn.close()
        return redirect('/listar_jogadores')
    return render_template('novo_jogador.html')

@app.route('/editar_jogador/<int:id>', methods=['GET', 'POST'])
def editar_jogador(id):
    conn = get_connection()
    cursor = conn.cursor()
    if request.method == 'POST':
        dados = request.form
        cursor.execute("""
            UPDATE Jogadores SET NomeUsuario=%s, Email=%s, Senha=%s, Id_Skin=%s, Tipo_User=%s, ImagemUsuario=%s, Moedas=%s, Gemas=%s, Partidas=%s, Vitorias=%s
            WHERE ID_Jogador=%s
        """, (
            dados['NomeUsuario'],
            dados['Email'],
            dados['Senha'],
            dados.get('Id_Skin'),
            dados.get('Tipo_User'),
            dados.get('ImagemUsuario'),
            dados.get('Moedas', 0),
            dados.get('Gemas', 0),
            dados.get('Partidas', 0),
            dados.get('Vitorias', 0),
            id
        ))
        conn.commit()
        conn.close()
        return redirect('/listar_jogadores')
    else:
        cursor.execute("SELECT * FROM Jogadores WHERE ID_Jogador = %s", (id,))
        colunas = [column[0] for column in cursor.description]
        jogador = dict(zip(colunas, cursor.fetchone()))
        conn.close()
        return render_template('editar_jogador.html', jogador=jogador)

@app.route('/confirmar_delete_jogador/<int:id>')
def confirmar_delete_jogador(id):
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Jogadores WHERE ID_Jogador = %s", (id,))
    row = cursor.fetchone()
    if row is None:
        conn.close()
        return "Jogador não encontrado", 404
    colunas = [column[0] for column in cursor.description]
    jogador = dict(zip(colunas, row))
    conn.close()
    return render_template('confirmar_delete_jogador.html', jogador=jogador)

@app.route('/deletar_jogador/<int:id>', methods=['POST'])
def deletar_jogador(id):
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("DELETE FROM Jogadores WHERE ID_Jogador = %s", (id,))
    conn.commit()
    conn.close()
    return redirect('/listar_jogadores')

if __name__ == '__main__':
    app.run(debug=True)
