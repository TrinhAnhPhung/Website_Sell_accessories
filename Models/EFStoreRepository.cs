namespace SportsStore.Models
{

    public class EFStoreRepository : IStoreRepository
    {

        private StoreDbContext context;

        public EFStoreRepository(StoreDbContext ctx)
        {

            context = ctx;

        }

        public IQueryable<Product> Products => context.Products;

        public void SaveProduct(Product product)
        {
            if (product.ProductID == 0)
            {
                context.Products.Add(product);
            }
            else
            {
                Product? dbEntry = context.Products.FirstOrDefault(p => p.ProductID == product.ProductID);
                if (dbEntry != null)
                {
                    dbEntry.Name = product.Name;
                    dbEntry.Description = product.Description;
                    dbEntry.Price = product.Price;
                    dbEntry.Category = product.Category;
                    dbEntry.SKU = product.SKU;
                    dbEntry.Color = product.Color;
                    dbEntry.Dimensions = product.Dimensions;
                    dbEntry.ImageUrl = product.ImageUrl;
                }
            }
            context.SaveChanges();
        }

        public void DeleteProduct(long productId)
        {
            Product? dbEntry = context.Products.FirstOrDefault(p => p.ProductID == productId);
            if (dbEntry != null)
            {
                context.Products.Remove(dbEntry);
                context.SaveChanges();
            }
        }
    }

}