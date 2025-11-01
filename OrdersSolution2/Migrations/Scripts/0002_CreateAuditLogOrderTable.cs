//using FluentMigrator;

//namespace Migrations.Scripts
//{
//    [Migration(2)]
//    public class CreateAuditLogOrderTable : Migration
//    {
//        public override void Up()
//        {
//            var sql = @"
//                create table if not exists audit_log_order (
//                    id bigserial not null primary key,
//                    order_id bigint not null,
//                    order_item_id bigint not null,
//                    customer_id bigint not null,
//                    order_status text not null,
//                    created_at timestamp with time zone not null,
//                    updated_at timestamp with time zone not null
//                );

//                create index if not exists idx_audit_log_order_id on audit_log_order (order_id);
//                create index if not exists idx_audit_log_customer_id on audit_log_order (customer_id);
//                create index if not exists idx_audit_log_created_at on audit_log_order (created_at);
//            ";

//            Execute.Sql(sql);
//        }

//        public override void Down()
//        {
//            // Миграции только вперед, особенно для аудит-таблиц
//            // Оставляем пустым для безопасности данных
//        }
//    }
//}



using FluentMigrator;

namespace Migrations.Scripts
{
    [Migration(2)]
    public class CreateAuditLogOrderTable : Migration
    {
        public override void Up()
        {
            var sql = @"
                CREATE TABLE IF NOT EXISTS audit_log_order (
                    id BIGSERIAL NOT NULL PRIMARY KEY,
                    order_id BIGINT NOT NULL,
                    order_item_id BIGINT NOT NULL,
                    customer_id BIGINT NOT NULL,
                    order_status TEXT NOT NULL,
                    created_at TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT NOW(),
                    updated_at TIMESTAMP WITH TIME ZONE NOT NULL DEFAULT NOW()
                );

                CREATE INDEX IF NOT EXISTS idx_audit_log_order_id ON audit_log_order (order_id);
                CREATE INDEX IF NOT EXISTS idx_audit_log_order_item_id ON audit_log_order (order_item_id);
                CREATE INDEX IF NOT EXISTS idx_audit_log_customer_id ON audit_log_order (customer_id);
                CREATE INDEX IF NOT EXISTS idx_audit_log_order_status ON audit_log_order (order_status);
                CREATE INDEX IF NOT EXISTS idx_audit_log_created_at ON audit_log_order (created_at);
                CREATE INDEX IF NOT EXISTS idx_audit_log_customer_created ON audit_log_order (customer_id, created_at);
                CREATE INDEX IF NOT EXISTS idx_audit_log_order_created ON audit_log_order (order_id, created_at);
            ";

            Execute.Sql(sql);
        }

        public override void Down()
        {
            //оставляем пустым для безопасности данных
        }
    }
}