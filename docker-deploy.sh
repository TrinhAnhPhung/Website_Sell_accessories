#!/bin/bash

# Script quan ly Docker deployment cho SportsStore
# Su dung: ./docker-deploy.sh [command]

set -e

# Mau sac cho output
RED='\033[0;31m'
GREEN='\033[0;32m'
YELLOW='\033[1;33m'
NC='\033[0m' # No Color

# Ham hien thi thong bao
info() {
    echo -e "${GREEN}[INFO]${NC} $1"
}

warn() {
    echo -e "${YELLOW}[WARN]${NC} $1"
}

error() {
    echo -e "${RED}[ERROR]${NC} $1"
}

# Ham kiem tra Docker da cai dat chua
check_docker() {
    if ! command -v docker &> /dev/null; then
        error "Docker chua duoc cai dat. Vui long cai dat Docker truoc."
        exit 1
    fi
    
    if ! command -v docker-compose &> /dev/null; then
        error "Docker Compose chua duoc cai dat. Vui long cai dat Docker Compose truoc."
        exit 1
    fi
    
    info "Docker va Docker Compose da duoc cai dat."
}

# Ham build images
build() {
    info "Bat dau build Docker images..."
    docker-compose build --no-cache
    info "Build thanh cong!"
}

# Ham khoi dong containers
start() {
    info "Khoi dong containers..."
    docker-compose up -d
    info "Containers da duoc khoi dong!"
    info "Ung dung dang chay tai: http://localhost:8080"
}

# Ham dung containers
stop() {
    info "Dung containers..."
    docker-compose stop
    info "Containers da duoc dung!"
}

# Ham restart containers
restart() {
    info "Restart containers..."
    docker-compose restart
    info "Containers da duoc restart!"
}

# Ham xem logs
logs() {
    info "Hien thi logs (Ctrl+C de thoat)..."
    docker-compose logs -f
}

# Ham xem trang thai
status() {
    info "Trang thai containers:"
    docker-compose ps
}

# Ham dung va xoa containers
down() {
    warn "Dung va xoa containers (du lieu trong volumes se duoc giu lai)..."
    read -p "Ban co chac chan muon tiep tuc? (y/N) " -n 1 -r
    echo
    if [[ $REPLY =~ ^[Yy]$ ]]; then
        docker-compose down
        info "Containers da duoc xoa!"
    else
        info "Huy bo."
    fi
}

# Ham xoa tat ca (bao gom volumes)
clean() {
    error "CANH BAO: Lenh nay se xoa TAT CA containers, images va DATA!"
    read -p "Ban co CHAC CHAN muon tiep tuc? (y/N) " -n 1 -r
    echo
    if [[ $REPLY =~ ^[Yy]$ ]]; then
        docker-compose down -v
        docker rmi sportsstore-webapp 2>/dev/null || true
        info "Da xoa tat ca!"
    else
        info "Huy bo."
    fi
}

# Ham khoi tao database
init_db() {
    info "Khoi tao database..."
    
    # Doi SQL Server khoi dong
    info "Doi SQL Server khoi dong (30 giay)..."
    sleep 30
    
    # Copy script vao container
    docker cp init-db.sql sportsstore-sqlserver:/tmp/
    
    # Chay script
    docker exec -it sportsstore-sqlserver /opt/mssql-tools/bin/sqlcmd \
        -S localhost -U sa -P YourStrong@Password123 \
        -i /tmp/init-db.sql
    
    info "Database da duoc khoi tao!"
}

# Ham backup database
backup_db() {
    info "Backup database..."
    
    BACKUP_DIR="./backups"
    BACKUP_FILE="Moji_backup_$(date +%Y%m%d_%H%M%S).bak"
    
    mkdir -p $BACKUP_DIR
    
    docker exec -it sportsstore-sqlserver /opt/mssql-tools/bin/sqlcmd \
        -S localhost -U sa -P YourStrong@Password123 \
        -Q "BACKUP DATABASE [Moji] TO DISK = N'/var/opt/mssql/backup/$BACKUP_FILE' WITH INIT"
    
    docker cp sportsstore-sqlserver:/var/opt/mssql/backup/$BACKUP_FILE $BACKUP_DIR/
    
    info "Backup thanh cong: $BACKUP_DIR/$BACKUP_FILE"
}

# Ham hien thi huong dan
help() {
    echo "SportsStore Docker Deployment Script"
    echo ""
    echo "Su dung: ./docker-deploy.sh [command]"
    echo ""
    echo "Commands:"
    echo "  build       - Build Docker images"
    echo "  start       - Khoi dong containers"
    echo "  stop        - Dung containers"
    echo "  restart     - Restart containers"
    echo "  logs        - Xem logs realtime"
    echo "  status      - Xem trang thai containers"
    echo "  down        - Dung va xoa containers (giu du lieu)"
    echo "  clean       - Xoa tat ca (bao gom du lieu)"
    echo "  init-db     - Khoi tao database"
    echo "  backup-db   - Backup database"
    echo "  deploy      - Build va khoi dong (full deployment)"
    echo "  help        - Hien thi huong dan nay"
    echo ""
}

# Ham deploy day du
deploy() {
    check_docker
    build
    start
    info "Doi 30 giay de containers khoi dong..."
    sleep 30
    init_db
    info "Deploy hoan tat!"
    info "Truy cap ung dung tai: http://localhost:8080"
}

# Main script
case "$1" in
    build)
        check_docker
        build
        ;;
    start)
        check_docker
        start
        ;;
    stop)
        stop
        ;;
    restart)
        restart
        ;;
    logs)
        logs
        ;;
    status)
        status
        ;;
    down)
        down
        ;;
    clean)
        clean
        ;;
    init-db)
        init_db
        ;;
    backup-db)
        backup_db
        ;;
    deploy)
        deploy
        ;;
    help|"")
        help
        ;;
    *)
        error "Lenh khong hop le: $1"
        help
        exit 1
        ;;
esac

