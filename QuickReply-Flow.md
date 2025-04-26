# QuickReply Flow in Digital Defender

This document provides a comprehensive analysis of the QuickReply feature in the Digital Defender application, detailing how replies are created, approved, and displayed on the web interface.

## Overview

The QuickReply feature allows users to quickly respond to social media posts using pre-defined content. This feature is designed to help users engage effectively in online discussions related to Palestine by providing them with ready-made, approved responses.

## Data Models

### Key Entities

1. **Post** - Represents content that can be shared, replied to, or reported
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
       public List<string> Comments { get; set; } // The actual reply content
       public string Attachment { get; set; }
       public System.Guid UserGuid { get; set; }
       public System.Guid PostGuid { get; set; }
   }
   ```

2. **Activity** - Tracks user interactions with posts (including replies)
   ```csharp
   public class Activity : Entity
   {
       public string Link { get; set; }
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

3. **SocialEmbedModel** - View model used to display social media content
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

## Creating QuickReply Content

### QuickReply Creation Flow

1. **Admin Creation**:
   - Admins create QuickReply content through the PostController
   - They use the `ManagePost` action to create new reply content
   - QuickReplies are created with PostType = Reply (value 1)
   - The content for replies is stored in the Comments field of the Post entity

2. **Submission Process**:
   - Admins enter the reply text in the Comments field
   - They specify a social media link to associate with the reply
   - They select the social media platform (Facebook, Instagram, Twitter, TikTok)
   - The post is submitted via the PostController's ManagePost method

3. **Storage**:
   - When a post is created, the PostService.CMSCreate or PostService.Create method is called
   - The post is saved to the MongoDB database with a status of PENDING or APPROVED (depending on whether it's created by an admin)
   - Each post is assigned a unique GUID for reference

## Approval Process

### QuickReply Moderation

1. **Initial Status**:
   - QuickReplies created by admins are automatically set to APPROVED status
   - QuickReplies submitted by regular users have an initial status of PENDING

2. **Review Process**:
   - Moderators can view pending content through the Post/Pending view
   - They can review the content and associated link
   - Moderators can approve or reject the content using the ReviewPost action

3. **Status Update**:
   - When a moderator approves a QuickReply, the PostService.Review method updates the post status to APPROVED
   - Rejected content is marked with status REJECTED
   - Only APPROVED content is shown to users in the QuickReply section

## Display and User Interaction

### Web Interface Flow

1. **Accessing QuickReply**:
   - Users navigate to the Explore page
   - They click on the "Quick Reply" option in the accordion menu
   - The system calls GetSocialEmbed with PostType.Reply (value 1)

2. **Content Selection**:
   - The PostService.Random method selects a random QuickReply that:
     - Has status APPROVED
     - Is active (IsActive = true)
     - Has not been used by the current user before
     - Matches the selected social media platform type

3. **Content Display**:
   - The selected reply is displayed in the _social_embed.cshtml partial view
   - The actual reply UI is rendered using _social_reply_action.cshtml
   - The user sees the reply content and instructions for using it

4. **User Interaction Steps**:
   - Step 1: User reviews the content displayed
   - Step 2: User clicks "Copy content and Reply on [Platform]" button
   - Step 3: The content is copied to clipboard and the original post opens in a new tab
   - Step 4: User pastes the reply in the original post
   - Step 5: User returns to Digital Defender and clicks "Confirm Reply"
   - Step 6 (Optional): User can upload a screenshot of their reply

### Activity Tracking

1. **Tracking User Actions**:
   - When a user confirms using a QuickReply, the ConfirmReply JavaScript function is called
   - This triggers the SubmitActivity function which sends data to the ExploreController.SendActivity endpoint

2. **Activity Recording**:
   - The ActivityService.Create method records the user's action
   - This creates an Activity record with:
     - The post GUID (linking to the QuickReply content)
     - The user's GUID
     - The social media platform type
     - Any optional screenshot attachment
   - This activity record prevents the same QuickReply from being shown to the user again

## Technical Implementation

### Key Components

1. **Controllers**:
   - ExploreController: Handles the user-facing QuickReply experience
   - PostController: Manages the creation and moderation of QuickReply content

2. **Services**:
   - PostService: Handles CRUD operations for QuickReply content
   - ActivityService: Tracks user interactions with QuickReplies

3. **Views**:
   - _social_embed.cshtml: Main container for social content display
   - _social_reply_action.cshtml: Specific UI for QuickReply interaction
   - _social_embed_header.cshtml: Header component with descriptive text

4. **JavaScript Functions**:
   - GetSocialEmbed(): Fetches random QuickReply content
   - CopyContent(): Copies reply text to clipboard
   - ConfirmReply(): Records user's confirmation of using the reply
   - SubmitActivity(): Sends activity data to the server

### Data Flow

1. **Content Creation Flow**:
   ```
   Admin UI → PostController.ManagePost → PostService.Create/CMSCreate → MongoDB
   ```

2. **Content Approval Flow**:
   ```
   Moderator UI → PostController.ReviewPost → PostService.Review → MongoDB
   ```

3. **Content Display Flow**:
   ```
   User UI → ExploreController.GetSocialEmbed → PostService.Random → _social_embed.cshtml → _social_reply_action.cshtml
   ```

4. **User Interaction Flow**:
   ```
   User Action → JavaScript (CopyContent, ConfirmReply) → ExploreController.SendActivity → ActivityService.Create → MongoDB
   ```

## Conclusion

The QuickReply feature in Digital Defender provides a streamlined way for users to engage in social media discussions with pre-approved content. The system ensures that content is properly moderated before being shown to users, and it tracks user interactions to avoid repetition and measure engagement. The feature combines backend services for content management with a user-friendly frontend interface that guides users through the process of using the QuickReplies effectively. 