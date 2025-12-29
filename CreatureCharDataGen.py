import os
import json

# 网站图片存放的根目录（相对于脚本的位置）
IMAGE_ROOT_DIR = './Char'
# 输出的 JS 文件名
OUTPUT_FILE = './image_data.js'
# 加载的分类列表（用于确保分类名正确）
CHARLIST_FILE = './charlist.json'
# 排除的文件夹名称
EXCLUDE_FOLDERS = ['Sprites']

# --- 1. 加载分类列表（仅用于参考）---
try:
    with open(CHARLIST_FILE, 'r', encoding='utf-8') as f:
        valid_categories = set(json.load(f))
except FileNotFoundError:
    print(f"警告：未找到分类文件 {CHARLIST_FILE}。将使用所有子文件夹名作为分类。")
    valid_categories = None

image_data_list = []
item_id = 1

print(f"正在递归扫描根目录: {IMAGE_ROOT_DIR}...")
print(f"将排除包含以下名称的文件夹中的文件: {EXCLUDE_FOLDERS}")

# --- 2. 递归遍历文件夹 ---
for root, dirs, files in os.walk(IMAGE_ROOT_DIR):

    # 路径检查：如果当前路径包含任何排除的文件夹名称，则跳过
    should_exclude = False
    for exclude_dir in EXCLUDE_FOLDERS:
        # 使用 os.sep 确保跨平台兼容性
        if os.sep + exclude_dir + os.sep in root + os.sep:
            should_exclude = True
            break

    if should_exclude:
        # 告诉 os.walk 不要进入这个目录的子目录
        dirs[:] = []
        continue

    # --- 提取角色名作为分类 (Category) ---
    # 我们只关心 'Char' 目录下的第一级子目录（即角色名）
    relative_path_parts = os.path.relpath(root, IMAGE_ROOT_DIR).split(os.sep)

    # 角色名是第一级子目录，确保不是根目录本身
    if len(relative_path_parts) > 0 and relative_path_parts[0] != '.':
        category_name = relative_path_parts[0]

        # 仅处理有效分类下的图片
        if valid_categories and category_name not in valid_categories:
            continue

        # 遍历当前目录下的所有文件
        for filename in files:
            if filename.lower().endswith(('.png', '.jpg', '.jpeg', '.webp')):
                # 完整的相对图片路径，例如：Char/Alisa/creature/Alisa_01.jpg
                full_image_path = os.path.join(root, filename).replace('\\', '/')

                image_data_list.append({
                    "id": item_id,
                    "name": os.path.splitext(filename)[0],
                    "category": category_name,
                    "filename": full_image_path  # 存储完整路径
                })
                item_id += 1

# --- 3. 生成 JavaScript 文件内容 ---
js_content = f"const imageData = {json.dumps(image_data_list, ensure_ascii=False, indent=4)};"

# --- 4. 写入文件 ---
with open(OUTPUT_FILE, 'w', encoding='utf-8') as f:
    f.write(js_content)

print(f"成功生成 {len(image_data_list)} 条数据到 {OUTPUT_FILE}。")
print(f"总图片数量：{len(image_data_list)}")