<?php
declare(strict_types=1);

class InventarioStore {
    private string $file;

    public function __construct(?string $file = null) {
        $this->file = $file ?? sys_get_temp_dir() . DIRECTORY_SEPARATOR . 'techstore_php_inventory.json';
        if (!file_exists($this->file)) {
            $seed = [
                'nextId' => 4,
                'items' => [
                    '1' => ['id' => 1, 'sku' => 'LAP-PRO-15', 'nombre' => 'Laptop Pro 15', 'categoria' => 'Computo', 'precio' => 18500.00, 'stock' => 12],
                    '2' => ['id' => 2, 'sku' => 'MOU-ERG-01', 'nombre' => 'Mouse Ergonomico Wireless', 'categoria' => 'Perifericos', 'precio' => 890.00, 'stock' => 35],
                    '3' => ['id' => 3, 'sku' => 'TEC-MEC-RGB', 'nombre' => 'Teclado Mecanico RGB', 'categoria' => 'Perifericos', 'precio' => 1650.00, 'stock' => 20],
                ],
            ];
            file_put_contents($this->file, json_encode($seed, JSON_PRETTY_PRINT));
        }
    }

    private function load(): array {
        return json_decode(file_get_contents($this->file), true);
    }

    private function save(array $data): void {
        file_put_contents($this->file, json_encode($data, JSON_PRETTY_PRINT));
    }

    public function findAll(?string $categoria = null): array {
        $items = array_values($this->load()['items']);
        if ($categoria) {
            $items = array_values(array_filter($items, fn($p) => strcasecmp($p['categoria'], $categoria) === 0));
        }
        return $items;
    }

    public function findById(int $id): ?array {
        return $this->load()['items'][(string)$id] ?? null;
    }

    public function create(array $input): array {
        $data = $this->load();
        $id = $data['nextId']++;
        $item = [
            'id' => $id,
            'sku' => (string)$input['sku'],
            'nombre' => (string)$input['nombre'],
            'categoria' => (string)$input['categoria'],
            'precio' => (float)$input['precio'],
            'stock' => (int)$input['stock'],
        ];
        $data['items'][(string)$id] = $item;
        $this->save($data);
        return $item;
    }

    public function replace(int $id, array $input): ?array {
        $data = $this->load();
        if (!isset($data['items'][(string)$id])) return null;
        $item = [
            'id' => $id,
            'sku' => (string)$input['sku'],
            'nombre' => (string)$input['nombre'],
            'categoria' => (string)$input['categoria'],
            'precio' => (float)$input['precio'],
            'stock' => (int)$input['stock'],
        ];
        $data['items'][(string)$id] = $item;
        $this->save($data);
        return $item;
    }

    public function patch(int $id, array $fields): ?array {
        $data = $this->load();
        if (!isset($data['items'][(string)$id])) return null;
        foreach (['nombre', 'categoria', 'precio', 'stock'] as $key) {
            if (array_key_exists($key, $fields)) {
                $data['items'][(string)$id][$key] = $key === 'precio' ? (float)$fields[$key] : ($key === 'stock' ? (int)$fields[$key] : (string)$fields[$key]);
            }
        }
        $this->save($data);
        return $data['items'][(string)$id];
    }

    public function delete(int $id): bool {
        $data = $this->load();
        if (!isset($data['items'][(string)$id])) return false;
        unset($data['items'][(string)$id]);
        $this->save($data);
        return true;
    }
}
