import os

# Создаем папку, если её нет
os.makedirs('raw_texts', exist_ok=True)

# Пишем файлы в разных кодировках и с разным "мусором"
texts = {
    'file1.txt': ('Привет, мир!   Это текст с  лишними пробелами.\n\nИ переносами строк.', 'utf-8'),
    'file2.txt': ('<p>Этот текст <b>пришел</b> из <a href="#">HTML</a> кода.</p>', 'utf-8'),
    'file3.txt': ('Текст в старой кодировке. Проверка связи.', 'cp1251') # Намеренно сохраним в cp1251
}

for filename, (content, encoding) in texts.items():
    with open(f'raw_texts/{filename}', 'w', encoding=encoding) as f:
        f.write(content)

print("Тестовые файлы созданы!")
