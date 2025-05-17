from flask import Flask, request, jsonify, render_template, redirect
import pyodbc
import os

app = Flask(__name__)

server = os.getenv("DB_SERVER")
database = os.getenv("DB_NAME")
username = os.getenv("DB_USERNAME")
password = os.getenv("DB_PASSWORD")
driver = os.getenv("DB_DRIVER")

# Configuração do SQL Server
conn_string = (
    f'DRIVER={driver};'
    f'SERVER={server};'
    f'DATABASE={database};'
    f'UID={username};'
    f'PWD={password};'
    f'Encrypt=yes;'
    f'TrustServerCertificate=no;'
    f'Connection Timeout=30;'
)

# Rota para listar itens
@app.route('/itens', methods=['GET'])
def listar_itens():
    conn = pyodbc.connect(conn_string)
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM itens")
    colunas = [column[0] for column in cursor.description]
    resultado = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return jsonify(resultado)

# Rota para criar item
@app.route('/itens', methods=['POST'])
def criar_item():
    dados = request.json
    conn = pyodbc.connect(conn_string)
    cursor = conn.cursor()
    cursor.execute("""
        INSERT INTO itens (Tipo_Item, Nome, Descricao, Imagem, EhGratis, ValorMoedas, Num_Vitorias)
        VALUES (?, ?, ?, ?, ?, ?, ?)
    """, (
        dados['Tipo_Item'],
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
    conn = pyodbc.connect(conn_string)
    cursor = conn.cursor()
    cursor.execute("""
        UPDATE itens SET 
            Tipo_Item = ?, 
            Nome = ?, 
            Descricao = ?, 
            Imagem = ?, 
            EhGratis = ?, 
            ValorMoedas = ?, 
            Num_Vitorias = ?
        WHERE ID_Item = ?
    """, (
        dados['Tipo_Item'],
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
    conn = pyodbc.connect(conn_string)
    cursor = conn.cursor()
    cursor.execute("DELETE FROM Itens WHERE ID_Item = ?", (id,))
    conn.commit()
    conn.close()
    return redirect('/listar_itens')

@app.route('/')
def home():
    return render_template('index.html')

# Página de listagem de itens
@app.route('/listar_itens')
def listar_itens_html():
    conn = pyodbc.connect(conn_string)
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM itens")
    colunas = [column[0] for column in cursor.description]
    resultado = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_itens.html', itens=resultado)

# Formulário para novo item
@app.route('/novo_item', methods=['GET', 'POST'])
def novo_item():
    if request.method == 'POST':
        dados = request.form
        conn = pyodbc.connect(conn_string)
        cursor = conn.cursor()
        cursor.execute("""
            INSERT INTO itens (Tipo_Item, Nome, Descricao, Imagem, EhGratis, ValorMoedas, Num_Vitorias)
            VALUES (?, ?, ?, ?, ?, ?, ?)
        """, (
            dados['Tipo_Item'],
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

# Formulário para editar item
@app.route('/editar_item/<int:id>', methods=['GET', 'POST'])
def editar_item(id):
    conn = pyodbc.connect(conn_string)
    cursor = conn.cursor()
    if request.method == 'POST':
        dados = request.form
        cursor.execute("""
            UPDATE itens SET 
                Tipo_Item = ?, Nome = ?, Descricao = ?, Imagem = ?, 
                EhGratis = ?, ValorMoedas = ?, Num_Vitorias = ?
            WHERE ID_Item = ?
        """, (
            dados['Tipo_Item'],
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
        cursor.execute("SELECT * FROM itens WHERE ID_Item = ?", (id,))
        colunas = [column[0] for column in cursor.description]
        item = dict(zip(colunas, cursor.fetchone()))
        conn.close()
        return render_template('editar_item.html', item=item)
    
# Tela de confirmação para deletar item
@app.route('/confirmar_delete_item/<int:id>')
def confirmar_delete_item(id):
    conn = pyodbc.connect(conn_string)
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM Itens WHERE ID_Item = ?", (id,))
    row = cursor.fetchone()
    
    if row is None:
        conn.close()
        return "Item não encontrado", 404

    colunas = [column[0] for column in cursor.description]
    item = dict(zip(colunas, row))
    conn.close()

    return render_template('confirmar_delete_item.html', item=item)

# ---------------- ROTAS DE JOGADORES ---------------- #

@app.route('/listar_jogadores')
def listar_jogadores():
    conn = pyodbc.connect(conn_string)
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM jogadores")
    colunas = [column[0] for column in cursor.description]
    jogadores = [dict(zip(colunas, row)) for row in cursor.fetchall()]
    conn.close()
    return render_template('listar_jogadores.html', jogadores=jogadores)

@app.route('/novo_jogador', methods=['GET', 'POST'])
def novo_jogador():
    if request.method == 'POST':
        dados = request.form
        conn = pyodbc.connect(conn_string)
        cursor = conn.cursor()
        cursor.execute("""
            INSERT INTO jogadores (NomeUsuario, Email, Senha, Id_Skin, ImagemUsuario, Moedas, Partidas, Vitorias)
            VALUES (?, ?, ?, ?, ?, ?, ?, ?)
        """, (
            dados['NomeUsuario'],
            dados['Email'],
            dados['Senha'],
            dados.get('Id_Skin'),
            dados.get('ImagemUsuario'),
            dados.get('Moedas', 0),
            dados.get('Partidas', 0),
            dados.get('Vitorias', 0)
        ))
        conn.commit()
        conn.close()
        return redirect('/listar_jogadores')
    return render_template('novo_jogador.html')

@app.route('/editar_jogador/<int:id>', methods=['GET', 'POST'])
def editar_jogador(id):
    conn = pyodbc.connect(conn_string)
    cursor = conn.cursor()
    if request.method == 'POST':
        dados = request.form
        cursor.execute("""
            UPDATE jogadores SET NomeUsuario=?, Email=?, Senha=?, Id_Skin=?, ImagemUsuario=?, Moedas=?, Partidas=?, Vitorias=?
            WHERE ID_Jogador=?
        """, (
            dados['NomeUsuario'],
            dados['Email'],
            dados['Senha'],
            dados.get('Id_Skin'),
            dados.get('ImagemUsuario'),
            dados.get('Moedas', 0),
            dados.get('Partidas', 0),
            dados.get('Vitorias', 0),
            id
        ))
        conn.commit()
        conn.close()
        return redirect('/listar_jogadores')
    else:
        cursor.execute("SELECT * FROM jogadores WHERE ID_Jogador = ?", (id,))
        colunas = [column[0] for column in cursor.description]
        jogador = dict(zip(colunas, cursor.fetchone()))
        conn.close()
        return render_template('editar_jogador.html', jogador=jogador)

@app.route('/confirmar_delete_jogador/<int:id>')
def confirmar_delete_jogador(id):
    conn = pyodbc.connect(conn_string)
    cursor = conn.cursor()
    cursor.execute("SELECT * FROM jogadores WHERE ID_Jogador = ?", (id,))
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
    conn = pyodbc.connect(conn_string)
    cursor = conn.cursor()
    cursor.execute("DELETE FROM jogadores WHERE ID_Jogador = ?", (id,))
    conn.commit()
    conn.close()
    return redirect('/listar_jogadores')

if __name__ == '__main__':
    app.run(debug=True)