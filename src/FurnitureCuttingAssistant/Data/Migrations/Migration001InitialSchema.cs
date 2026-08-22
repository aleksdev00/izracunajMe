using SQLite;

namespace FurnitureCuttingAssistant.Data.Migrations;

public sealed class Migration001InitialSchema : IDatabaseMigration
{
    public int Version => 1;

    public void Apply(SQLiteConnection connection)
    {
        ArgumentNullException.ThrowIfNull(connection);
        connection.Execute("CREATE TABLE projects (id TEXT PRIMARY KEY NOT NULL, name TEXT NOT NULL, note TEXT NULL, created_at TEXT NOT NULL, updated_at TEXT NOT NULL)");
        connection.Execute("CREATE INDEX ix_projects_updated_at ON projects(updated_at DESC)");
        connection.Execute("CREATE TABLE furniture_elements (id TEXT PRIMARY KEY NOT NULL, project_id TEXT NOT NULL, name TEXT NOT NULL, width_mm NUMERIC NULL, height_mm NUMERIC NULL, depth_mm NUMERIC NULL, note TEXT NULL, sort_order INTEGER NOT NULL DEFAULT 0, created_at TEXT NOT NULL, updated_at TEXT NOT NULL, FOREIGN KEY (project_id) REFERENCES projects(id) ON DELETE CASCADE)");
        connection.Execute("CREATE INDEX ix_furniture_elements_project_id ON furniture_elements(project_id)");
        connection.Execute("CREATE TABLE materials (id TEXT PRIMARY KEY NOT NULL, name TEXT NOT NULL, code TEXT NULL, type TEXT NOT NULL CHECK (type IN ('chipboard','worktop','hdf_hardboard','mdf','other')), thickness_mm NUMERIC NOT NULL CHECK (thickness_mm > 0), manufacturer TEXT NULL, supplier TEXT NULL, is_custom INTEGER NOT NULL DEFAULT 0 CHECK (is_custom IN (0,1)), is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)), created_at TEXT NOT NULL, updated_at TEXT NOT NULL)");
        connection.Execute("CREATE INDEX ix_materials_type ON materials(type)");
        connection.Execute("CREATE INDEX ix_materials_is_active ON materials(is_active)");
        connection.Execute("CREATE INDEX ix_materials_code ON materials(code)");
        connection.Execute("CREATE TABLE project_materials (project_id TEXT NOT NULL, material_id TEXT NOT NULL, alias TEXT NULL, sort_order INTEGER NOT NULL DEFAULT 0, PRIMARY KEY (project_id, material_id), FOREIGN KEY (project_id) REFERENCES projects(id) ON DELETE CASCADE, FOREIGN KEY (material_id) REFERENCES materials(id) ON DELETE RESTRICT)");
        connection.Execute("CREATE TABLE parts (id TEXT PRIMARY KEY NOT NULL, furniture_element_id TEXT NOT NULL, name TEXT NOT NULL, quantity INTEGER NOT NULL CHECK (quantity > 0), length_mm NUMERIC NOT NULL CHECK (length_mm > 0), width_mm NUMERIC NOT NULL CHECK (width_mm > 0), material_id TEXT NOT NULL, note TEXT NULL, value_origin TEXT NOT NULL DEFAULT 'manual' CHECK (value_origin IN ('manual','calculated','template','imported')), is_manually_modified INTEGER NOT NULL DEFAULT 0 CHECK (is_manually_modified IN (0,1)), sort_order INTEGER NOT NULL DEFAULT 0, created_at TEXT NOT NULL, updated_at TEXT NOT NULL, FOREIGN KEY (furniture_element_id) REFERENCES furniture_elements(id) ON DELETE CASCADE, FOREIGN KEY (material_id) REFERENCES materials(id) ON DELETE RESTRICT)");
        connection.Execute("CREATE INDEX ix_parts_furniture_element_id ON parts(furniture_element_id)");
        connection.Execute("CREATE INDEX ix_parts_material_id ON parts(material_id)");
        connection.Execute("CREATE TABLE edge_bands (id TEXT PRIMARY KEY NOT NULL, name TEXT NOT NULL, code TEXT NULL, type TEXT NOT NULL CHECK (type IN ('abs','pvc','melamine','veneer','other')), thickness_mm NUMERIC NOT NULL CHECK (thickness_mm > 0), manufacturer TEXT NULL, supplier TEXT NULL, is_custom INTEGER NOT NULL DEFAULT 0 CHECK (is_custom IN (0,1)), is_active INTEGER NOT NULL DEFAULT 1 CHECK (is_active IN (0,1)), created_at TEXT NOT NULL, updated_at TEXT NOT NULL)");
        connection.Execute("CREATE INDEX ix_edge_bands_type ON edge_bands(type)");
        connection.Execute("CREATE INDEX ix_edge_bands_is_active ON edge_bands(is_active)");
        connection.Execute("CREATE INDEX ix_edge_bands_code ON edge_bands(code)");
        connection.Execute("CREATE TABLE edge_band_assignments (id TEXT PRIMARY KEY NOT NULL, part_id TEXT NOT NULL, side TEXT NOT NULL CHECK (side IN ('top','right','bottom','left')), edge_band_id TEXT NOT NULL, created_at TEXT NOT NULL, updated_at TEXT NOT NULL, FOREIGN KEY (part_id) REFERENCES parts(id) ON DELETE CASCADE, FOREIGN KEY (edge_band_id) REFERENCES edge_bands(id) ON DELETE RESTRICT, UNIQUE (part_id, side))");
        connection.Execute("CREATE INDEX ix_edge_band_assignments_part_id ON edge_band_assignments(part_id)");
        connection.Execute("CREATE INDEX ix_edge_band_assignments_edge_band_id ON edge_band_assignments(edge_band_id)");
        connection.Execute("CREATE TABLE app_settings (key TEXT PRIMARY KEY NOT NULL, value TEXT NULL)");
    }
}
