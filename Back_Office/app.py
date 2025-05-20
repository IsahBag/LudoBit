from flask import Flask, request, jsonify, render_template, redirect
from datetime import datetime
import pymssql
import os
from dotenv import load_dotenv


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

@app.route('/')
def home():
    return render_template('index.html')

# Rota para listar itens
@app.route('/listar_itens')
def listar_itens_html():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Itens")
    colunas = [column[0] for column in cursor.description]
    resultado = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_itens.html', itens=resultado)

# Rota para criar item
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
        cursor.execute("SELECT * FROM Itens")
        colunas = [column[0] for column in cursor.description]
        itens = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()
        return render_template('listar_itens.html', itens=itens, mensagem="Item criado com sucesso!", tipo="success")
    return render_template('novo_item.html')

# Rota para editar item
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
        cursor.execute("SELECT * FROM Itens")
        colunas = [column[0] for column in cursor.description]
        itens = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()
        return render_template('listar_itens.html', itens=itens, mensagem="Item atualizado com sucesso!", tipo="success")
    else:
        cursor.execute("SELECT * FROM Itens WHERE ID_Item = %s", (id,))
        colunas = [column[0] for column in cursor.description]
        item = dict(zip(colunas, cursor.fetchone()))
        conn.close()
        return render_template('editar_item.html', item=item)
    
# Rota para deletar item
@app.route('/deletar_item/<int:id>', methods=['POST'])
def deletar_item(id):
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("DELETE FROM Itens WHERE ID_Item = %s", (id,))
    conn.commit()
    cursor.execute("SELECT * FROM Itens")
    colunas = [column[0] for column in cursor.description]
    itens = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_itens.html', itens=itens, mensagem="Item excluído com sucesso!", tipo="success")

# Confirmar exclusão do item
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

# Rota para listar jogadores
@app.route('/listar_jogadores')
def listar_jogadores():
    mensagem = request.args.get('mensagem')
    tipo = request.args.get('tipo')
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Jogadores")
    colunas = [column[0] for column in cursor.description]
    jogadores = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_jogadores.html', jogadores=jogadores, mensagem=mensagem, tipo=tipo)


# Rota para criar novo jogador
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
        return redirect('/listar_jogadores?mensagem=Jogador criado com sucesso!&tipo=success')
    return render_template('novo_jogador.html')


# Rota para editar jogador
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
        return redirect('/listar_jogadores?mensagem=Jogador atualizado com sucesso!&tipo=success')
    else:
        cursor.execute("SELECT * FROM Jogadores WHERE ID_Jogador = %s", (id,))
        colunas = [column[0] for column in cursor.description]
        jogador = dict(zip(colunas, cursor.fetchone()))
        conn.close()
        return render_template('editar_jogador.html', jogador=jogador)


# Rota para excluir jogador
@app.route('/deletar_jogador/<int:id>', methods=['POST'])
def deletar_jogador(id):
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("DELETE FROM Jogadores WHERE ID_Jogador = %s", (id,))
    conn.commit()
    conn.close()
    return redirect('/listar_jogadores?mensagem=Jogador excluído com sucesso!&tipo=success')


# Confirmação da exclusão do jogador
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

# ----------- ROTAS DE COMPRAS ----------- #

# Rota para listar compras
@app.route('/listar_compras')
def listar_compras():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Compra")
    colunas = [column[0] for column in cursor.description]
    compras = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_compras.html', compras=compras)

# Rota para criar nova compra
@app.route('/nova_compra', methods=['GET', 'POST'])
def nova_compra():
    if request.method == 'POST':
        dados = request.form
        conn = get_connection()
        cursor = conn.cursor()
        cursor.execute("""
            INSERT INTO Compra (ID_Jogador, ID_Item)
            VALUES (%s, %s)
        """, (
            dados['ID_Jogador'],
            dados['ID_Item']
        ))
        conn.commit()
        cursor.execute("SELECT * FROM Compra")
        colunas = [column[0] for column in cursor.description]
        compras = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()
        return render_template('listar_compras.html', compras=compras, mensagem="Compra registrada com sucesso!", tipo="success")
    return render_template('nova_compra.html')

# Rota para editar compra
@app.route('/editar_compra/<int:id>', methods=['GET', 'POST'])
def editar_compra(id):
    conn = get_connection()
    cursor = conn.cursor()
    if request.method == 'POST':
        dados = request.form
        cursor.execute("""
            UPDATE Compra SET ID_Jogador = %s, ID_Item = %s
            WHERE ID_Compra = %s
        """, (
            dados['ID_Jogador'],
            dados['ID_Item'],
            id
        ))
        conn.commit()
        cursor.execute("SELECT * FROM Compra")
        colunas = [column[0] for column in cursor.description]
        compras = [dict(zip(colunas, row)) for row in cursor.fetchall()]
        conn.close()
        return render_template('listar_compras.html', compras=compras, mensagem="Compra atualizada com sucesso!", tipo="success")
    else:
        cursor.execute("SELECT * FROM Compra WHERE ID_Compra = %s", (id,))
        colunas = [column[0] for column in cursor.description]
        compra = dict(zip(colunas, cursor.fetchone()))
        conn.close()
        return render_template('editar_compra.html', compra=compra)

# Rota para excluir compra
@app.route('/deletar_compra/<int:id>', methods=['POST'])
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
@app.route('/confirmar_delete_compra/<int:id>')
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


# ----------- ROTAS PARA LISTAR PARTIDAS E HISTORICO ----------- #

# Rota para listar partidas
@app.route('/listar_partidas')
def listar_partidas():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Partida")
    colunas = [column[0] for column in cursor.description]
    partidas = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_partidas.html', partidas=partidas)

# Rota para listar histórico
@app.route('/listar_historico')
def listar_historico():
    conn = get_connection()
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Historico")
    colunas = [column[0] for column in cursor.description]
    historico = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_historico.html', historico=historico)

if __name__ == '__main__':
    app.run(debug=True)