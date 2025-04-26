// Connect to the digitaldefender database
db = db.getSiblingDB('digitaldefender');

// Get all collection names
var collections = db.getCollectionNames();
print("Available collections:");
collections.forEach(function(collectionName) {
  print(" - " + collectionName);
});

// For each collection, print some sample documents
collections.forEach(function(collectionName) {
  print("\nSample documents from " + collectionName + ":");
  
  // Count documents in the collection
  var count = db[collectionName].countDocuments({});
  print("Total documents: " + count);
  
  // Get up to 3 documents from the collection
  var docs = db[collectionName].find({}).limit(3).toArray();
  if (docs.length > 0) {
    docs.forEach(function(doc) {
      print(JSON.stringify(doc, null, 2));
    });
  } else {
    print("No documents found in this collection");
  }
});

// Show media records
print("\nSpecifically looking for Media documents:");
var mediaCount = db.Media.countDocuments({});
print("Total Media documents: " + mediaCount);

if (mediaCount > 0) {
  var mediaRecords = db.Media.find({}).limit(10).toArray();
  mediaRecords.forEach(function(media) {
    print("MediaGuid: " + media.MediaGuid);
    print("MediaType: " + media.MediaType);
    print("Extension: " + media.Extension);
    print("Path: " + media.RelativeUrl + "/" + media.MediaGuid + media.Extension);
    print("-------------------");
  });
} 