# Tra la prova Lua e un MariaDB vero: legge una richiesta JSON per riga, risponde con una riga JSON. Fa la parte di oxmysql.
# Linux: sql.py <fifo_query> <fifo_risposta>, socket /run/mysqld/mysqld.sock.
# Windows (niente FIFO): sql.py --dir <cartella> scambia q e a con la prova Lua; si collega a 127.0.0.1:3307 (o NEXO_SQL_HOST/NEXO_SQL_PORT).
import json, os, sys, time, datetime
import pymysql
host = os.environ.get('NEXO_SQL_HOST')
if os.name == 'nt' and not host: host = '127.0.0.1'
port = int(os.environ.get('NEXO_SQL_PORT') or (3307 if host else 3306))
user = os.environ.get('NEXO_SQL_USER') or 'root'
password = os.environ.get('NEXO_SQL_PASSWORD') or ''
if host:
    db = pymysql.connect(host=host, port=port, user=user, password=password, autocommit=True, cursorclass=pymysql.cursors.DictCursor)
else:
    db = pymysql.connect(unix_socket='/run/mysqld/mysqld.sock', user=user, password=password, autocommit=True, cursorclass=pymysql.cursors.DictCursor)
with db.cursor() as c:  # si riparte sempre da un database vuoto
    for s in ('DROP DATABASE IF EXISTS nexo_prova', 'CREATE DATABASE nexo_prova CHARACTER SET utf8mb4', 'USE nexo_prova'): c.execute(s)
def plain(v): return v.isoformat() if isinstance(v, (datetime.date, datetime.datetime)) else v.decode() if isinstance(v, bytes) else float(v) if v.__class__.__name__ == 'Decimal' else v
def answer(line):
    r = json.loads(line)
    try:
        with db.cursor() as c:
            sql = r['sql'].replace('%', '%%').replace('?', '%s')
            assert sql.count('%s') == len(r['params']), 'parametri'
            c.execute(sql, r['params']) if r['params'] else c.execute(r['sql'])
            out = [{k: plain(v) for k, v in row.items() if v is not None} for row in c.fetchall()] if c.description else {'affectedRows': c.rowcount}
        return {'ok': True, 'out': out}
    except Exception as e:
        return {'ok': False, 'err': str(e)}
if len(sys.argv) >= 3 and sys.argv[1] == '--dir':
    d = sys.argv[2]
    stop = os.path.join(d, 'stop')
    with open(os.path.join(d, 'ready'), 'w', encoding='utf-8') as f: f.write('ok\n')
    n = 0
    while not os.path.exists(stop):
        n += 1
        qf = os.path.join(d, 'q_%d' % n)
        line = None
        for _ in range(30000):  # ~60 secondi
            if os.path.exists(stop): break
            try:
                with open(qf, encoding='utf-8') as f: line = f.readline()
                break
            except (FileNotFoundError, PermissionError):
                time.sleep(0.002)
        if line is None: break
        for _ in range(500):
            try: os.remove(qf); break
            except FileNotFoundError: break
            except PermissionError: time.sleep(0.002)
        af = os.path.join(d, 'a_%d' % n)
        reply = json.dumps(answer(line)) + '\n'
        for _ in range(500):
            try:
                with open(af + '.tmp', 'w', encoding='utf-8', newline='\n') as f: f.write(reply)
                os.replace(af + '.tmp', af)
                break
            except PermissionError: time.sleep(0.002)
else:
    with open(sys.argv[1], encoding='utf-8') as q, open(sys.argv[2], 'w', encoding='utf-8', newline='\n') as a:
        for line in q:
            if not line.strip(): continue
            a.write(json.dumps(answer(line)) + '\n')
            a.flush()
