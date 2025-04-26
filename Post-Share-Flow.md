# Post & Share Flow in Digital Defender

This document provides a comprehensive analysis of the Post & Share feature in the Digital Defender application, detailing how content is created, approved, and shared on social media platforms.

## Overview

The Post & Share feature is the core content distribution mechanism in Digital Defender. It allows users to download curated video content about Palestine and share it on their social media platforms. This feature promotes accurate information and positive narratives by providing users with high-quality, pre-approved content to distribute through their own social networks.

## Data Models

### Key Entities

1. **Post** - Represents shareable content
   ```csharp
   public partial class Post : Entity
   {
       public string OriginalLink { get; set; }
       public string Link { get; set; }
       public System.DateTime PublishedOn { get; set; }
       public System.DateTime? UnpublishedOn { get; set; }
       public bool IsActive { get; set; }
       public bool IsDeleted { get; set; }
       public int SocialType { get; set; } // Facebook, Instagram, Twitter, TikTok
       public int Type { get; set; } // Post, Reply, Report
       public int StatusID { get; set; } // PENDING, APPROVED, REJECTED
       public string Thumbnail { get; set; }
       public List<string> Comments { get; set; } // Optional captions for the content
       public string Attachment { get; set; } // Reference to the video media
       public System.Guid UserGuid { get; set; }
       public System.Guid PostGuid { get; set; }
   }
   ```

2. **Media** - Stores video content for sharing
   ```csharp
   public class Media : Entity
   {
       public string Name { get; set; }
       public string Extension { get; set; }
       public MediaType MediaType { get; set; }
       public string RelativeUrl { get; set; }
       public long Size { get; set; }
       public int Year { get; set; }
       public int Month { get; set; }
       public int Day { get; set; }
       public bool IsDeleted { get; set; }
       public System.Guid CreatedBy { get; set; }
       public System.Guid MediaGuid { get; set; }
   }
   ```

3. **Activity** - Tracks user sharing actions
   ```csharp
   public class Activity : Entity
   {
       public string Link { get; set; } // User's social media post URL
       public string Attachment { get; set; }
       public int Type { get; set; }
       public string PostLink { get; set; }
       public int SocialType { get; set; }
       public bool IsDeleted { get; set; }
       public System.Guid UserGuid { get; set; }
       public System.Guid PostGuid { get; set; }
       public System.Guid ActivityGuid { get; set; }
   }
   ```

4. **SocialEmbedModel** - View model used for displaying shareable content
   ```csharp
   public class SocialEmbedModel
   {
       public string Link { get; set; }
       public string Content { get; set; }
       public SocialType SocialType { get; set; }
       public PostType PostType { get; set; }
       public string Embed { get; set; }
       public string Attachment { get; set; }
       public Guid Guid { get; set; }
   }
   ```

## Creating Shareable Content

### Content Creation Flow

1. **Admin Upload**:
   - Admins create shareable content through the PostController
   - They use the `ManagePost` action to upload new video content
   - Posts are created with PostType = Post (value 0)
   - The video file is uploaded and processed by the MediaService
   - Optional captions can be added to the Comments field

2. **Media Processing**:
   - When a video is uploaded, it's handled by the MediaService.Create method
   - The file is saved to the appropriate directory structure (year/month/day)
   - A unique GUID is assigned to the media
   - File details like type, size, and path are stored in the Media entity
   - The Post entity references this media through the Attachment field

3. **Storage**:
   - Video files are stored in a hierarchical directory structure
   - The files are organized by media type, year, month, and day
   - File naming follows a GUID-based pattern to ensure uniqueness
   - The storage path is configurable through the StorageService

## Approval Process

### Content Moderation

1. **Initial Status**:
   - Content created by admins is automatically set to APPROVED status
   - If the system allows user submissions, they would initially have PENDING status

2. **Review Process**:
   - Moderators can view and manage content through the Post/Index view
   - They can review the video content quality and associated captions
   - Content can be activated/deactivated using the ActivateDeactivate action

3. **Status Update**:
   - When approved, the PostService.Review method updates the post status to APPROVED
   - Only APPROVED and active content is shown to users in the Post & Share section

## Display and User Interaction

### Web Interface Flow

1. **Accessing Post & Share**:
   - Users navigate to the Explore page
   - The "Post & Share" option is selected by default in the accordion menu
   - The system calls GetSocialEmbed with PostType.Post (value 0)

2. **Content Selection**:
   - The PostService.Random method selects random shareable content that:
     - Has status APPROVED
     - Is active (IsActive = true)
     - Has not been shared by the current user before
     - Matches the selected social media platform type

3. **Content Display**:
   - The selected content is displayed in the _social_embed.cshtml partial view
   - The video player is shown with download controls
   - The sharing UI is rendered using _social_share_action.cshtml

4. **User Interaction Steps**:
   - Step 1: User downloads the video content by clicking "Download Content"
   - Step 2: User uploads the video to their social media platform
   - Step 3: User returns to Digital Defender and enters the URL of their post
   - Step 4: User clicks "Confirm Post" to record their sharing activity

### Activity Tracking

1. **Tracking Shares**:
   - When a user confirms sharing content, the ConfirmPost JavaScript function is called
   - This triggers the SubmitActivity function which sends data to ExploreController.SendActivity
   - The activity is recorded with Type = PostType.Post

2. **Activity Recording**:
   - The ActivityService.Create method records the user's sharing action
   - This creates an Activity record with:
     - The post GUID (linking to the shared content)
     - The user's GUID
     - The social media platform type
     - The URL where the user posted the content
   - This activity record prevents the same content from being shown to the user for sharing again

## Technical Implementation

### Key Components

1. **Controllers**:
   - ExploreController: Handles the user-facing Post & Share experience
   - PostController: Manages the creation and moderation of shareable content
   - MediaController: Handles video file serving and download

2. **Services**:
   - PostService: Handles CRUD operations for shareable content
   - MediaService: Manages video file storage and retrieval
   - ActivityService: Tracks user sharing activities

3. **Views**:
   - _social_embed.cshtml: Main container for displaying shareable content
   - _social_share_action.cshtml: Specific UI for sharing interaction
   - _social_embed_header.cshtml: Header component with descriptive text

4. **JavaScript Functions**:
   - GetSocialEmbed(): Fetches random content to share
   - DownloadContent(): Handles the video download process
   - InitializeShare(): Sets up event handlers for URL validation
   - ConfirmPost(): Records user's confirmation of content sharing
   - SubmitActivity(): Sends sharing activity data to the server

### Data Flow

1. **Content Creation Flow**:
   ```
   Admin UI → PostController.ManagePost → MediaService.Create → FileSystem → PostService.Create/CMSCreate → MongoDB
   ```

2. **Content Serving Flow**:
   ```
   User Request → ExploreController.GetSocialEmbed → PostService.Random → _social_embed.cshtml → _social_share_action.cshtml
   ```

3. **Content Download Flow**:
   ```
   User Download → ExploreController.Download → MediaService.Get → FileSystem → Browser Download
   ```

4. **Sharing Confirmation Flow**:
   ```
   User Action → JavaScript (DownloadContent, ConfirmPost) → ExploreController.SendActivity → ActivityService.Create → MongoDB
   ```

## Unique Aspects of Post & Share

### Video-Centric Design

The Post & Share feature is built around video content, with several specialized components:

1. **Video Player**: Embedded video player with download controls but no sharing buttons
2. **Download Mechanism**: Direct file download through ExploreController.Download endpoint
3. **File Organization**: Year/month/day directory structure for efficient media management
4. **URL Validation**: Platform-specific regex patterns to validate posted content URLs

### Multi-Platform Support

The feature supports sharing across multiple social media platforms:

1. **Platform Selection**: Users can select which platform they want to share on
2. **Custom Validation**: Each platform has specific URL validation patterns
3. **Adaptation**: The UI adapts to show platform-specific placeholder text
4. **Tracking**: Platform-specific sharing is recorded in the activity log

### Differentiation from Other Features

1. **Content Type**: While QuickReply and Report focus on text and external content, Post & Share centers on internally hosted video
2. **Flow Direction**: Post & Share pushes content outward to social platforms, rather than responding to existing content
3. **Media Handling**: Includes sophisticated media storage, processing, and delivery components
4. **User Action**: Requires users to download and manually upload content, ensuring intentional sharing

## Conclusion

The Post & Share feature in Digital Defender provides users with curated video content to share on their social media platforms, helping to spread accurate information and positive narratives about Palestine. The system manages the full lifecycle of content - from creation and storage through to user distribution and activity tracking. This feature forms the core distribution mechanism of the Digital Defender platform, enabling users to become active participants in countering misinformation through quality content sharing. 