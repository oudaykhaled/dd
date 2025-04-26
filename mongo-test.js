// Test MongoDB connection
db = db.getSiblingDB('digitaldefender');
print("Connected to MongoDB database: digitaldefender");
print("Collections:");
db.getCollectionNames().forEach(function(collection) {
  print(" - " + collection);
}); 