# Report & Protect Flow in Digital Defender

This document provides a comprehensive analysis of the Report & Protect feature in the Digital Defender application, detailing how report content is created, approved, and displayed on the web interface.

## Overview

The Report & Protect feature allows users to report harmful or misleading content related to Palestine on social media platforms. The system provides users with step-by-step guidance on how to report such content, helping them take action to reduce misinformation and harmful narratives on social platforms.

## Data Models

### Key Entities

1. **Post** - Represents content that needs to be reported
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
       public List<string> Comments { get; set; } // Additional reporting instructions
       public string Attachment { get; set; }
       public System.Guid UserGuid { get; set; }
       public System.Guid PostGuid { get; set; }
   }
   ```

2. **Activity** - Tracks user reporting actions
   ```csharp
   public class Activity : Entity
   {
       public string Link { get; set; }
       public string Attachment { get; set; } // Optional screenshot of report
       public int Type { get; set; } // Report type
       public string PostLink { get; set; }
       public int SocialType { get; set; }
       public bool IsDeleted { get; set; }
       public System.Guid UserGuid { get; set; }
       public System.Guid PostGuid { get; set; }
       public System.Guid ActivityGuid { get; set; }
   }
   ```

3. **SocialEmbedModel** - View model used to display report content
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

## Creating Report Content

### Report Content Creation Flow

1. **Admin Creation**:
   - Admins create report content through the PostController
   - They use the `ManagePost` action to create new content to report
   - Reports are created with PostType = Report (value 2)
   - The links to problematic content are stored in the Link field
   - Optional comments/instructions can be added to the Comments field

2. **User Submission Process**:
   - Regular users can also submit harmful content they've found through the interface
   - They navigate to the "Submit negative content" option in the Explore view
   - They enter the URL of the problematic social media content
   - The submission is sent via the ExploreController's SendContent method
   - These submissions receive initial PENDING status until reviewed by moderators

3. **Storage**:
   - When report content is created, the PostService.Create or PostService.CMSCreate method is called
   - The content is saved to the MongoDB database with appropriate status
   - Each report post is assigned a unique GUID for reference

## Approval Process

### Report Content Moderation

1. **Initial Status**:
   - Reports created by admins are automatically set to APPROVED status
   - Reports submitted by regular users have an initial status of PENDING

2. **Review Process**:
   - Moderators can view pending reports through the Post/Pending view
   - They can review the content and associated links
   - Moderators approve or reject the report content using the ReviewPost action

3. **Status Update**:
   - When approved, the PostService.Review method updates the report status to APPROVED
   - Rejected reports are marked with status REJECTED
   - Only APPROVED reports are shown to users in the Report & Protect section

## Display and User Interaction

### Web Interface Flow

1. **Accessing Report & Protect**:
   - Users navigate to the Explore page
   - They click on the "Report & Protect" option in the accordion menu
   - The system calls GetSocialEmbed with PostType.Report (value 2)

2. **Content Selection**:
   - The PostService.Random method selects a random report item that:
     - Has status APPROVED
     - Is active (IsActive = true)
     - Has not been reported by the current user before
     - Matches the selected social media platform type

3. **Content Display**:
   - The selected report content is displayed in the _social_embed.cshtml partial view
   - The actual reporting UI is rendered using _social_report_action.cshtml
   - The user sees the embedded problematic content and reporting instructions

4. **User Interaction Steps**:
   - Step 1: User is instructed to open the post by clicking the "Report on [Platform]" button
   - Step 2: User is guided to tap the three dots icon (⋯) on the post
   - Step 3: User is told to click "Report"
   - Step 4: User is instructed to select "Hate speech or symbols" as the issue type
   - Step 5: User submits the report on the platform
   - Step 6: User returns to Digital Defender and clicks "Confirm Report"

### Activity Tracking

1. **Tracking Reports**:
   - When a user confirms reporting content, the ConfirmReport JavaScript function is called
   - This triggers the SubmitActivity function which sends data to ExploreController.SendActivity
   - The activity is recorded with Type = PostType.Report

2. **Activity Recording**:
   - The ActivityService.Create method records the user's reporting action
   - This creates an Activity record with:
     - The post GUID (linking to the reported content)
     - The user's GUID
     - The social media platform type
     - The timestamp of the report
   - This activity record prevents the same content from being shown to the user for reporting again

## Technical Implementation

### Key Components

1. **Controllers**:
   - ExploreController: Handles the user-facing Report & Protect experience
   - PostController: Manages the creation and moderation of report content

2. **Services**:
   - PostService: Handles CRUD operations for report content
   - ActivityService: Tracks user reporting activities

3. **Views**:
   - _social_embed.cshtml: Main container for embedding problematic content
   - _social_report_action.cshtml: Specific UI for reporting interaction with step-by-step guidance
   - _social_embed_header.cshtml: Header component with descriptive text

4. **JavaScript Functions**:
   - GetSocialEmbed(): Fetches random content to report
   - ReportPost(): Opens the post in a new tab for reporting
   - ConfirmReport(): Records user's confirmation of report submission
   - SubmitActivity(): Sends reporting activity data to the server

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
   User UI → ExploreController.GetSocialEmbed → PostService.Random → _social_embed.cshtml → _social_report_action.cshtml
   ```

4. **User Interaction Flow**:
   ```
   User Action → JavaScript (ReportPost, ConfirmReport) → ExploreController.SendActivity → ActivityService.Create → MongoDB
   ```

## Unique Aspects of Report & Protect

### Visual Guidance

The Report & Protect feature includes clear step-by-step instructions with numbered steps and visual cues to guide users through the reporting process on various social media platforms. The interface is designed with:

1. **Sequential Steps**: Numbered instructions that walk users through each action
2. **Visual Emphasis**: Red-colored text for the "Report" button to make it stand out
3. **Platform-Specific Guidance**: Instructions tailored to the specific social media platform
4. **Confirmation Mechanism**: A dedicated red "Confirm Report" button that tracks the user's action

### Differentiation from QuickReply

While QuickReply focuses on constructive engagement through pre-approved comments, Report & Protect takes a protective approach:

1. **Purpose**: Aimed at reducing harmful content rather than engaging with it
2. **Process**: Guides users through the platform's reporting mechanisms
3. **UI Design**: Uses warning colors (red) and exclamation icons to signify importance
4. **Instructions**: Provides platform-specific reporting steps rather than content to copy

## Conclusion

The Report & Protect feature in Digital Defender provides users with a systematic way to identify and report harmful content related to Palestine. By guiding users through the reporting process and tracking their actions, the system helps create a coordinated effort to reduce misinformation and hate speech. The feature demonstrates Digital Defender's commitment not just to promoting positive content, but also to actively countering harmful narratives on social media platforms. 